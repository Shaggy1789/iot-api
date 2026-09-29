using System.Collections.Concurrent;
using System.Text;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Protocol;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Mqtt;

namespace SIGMA_TI_API.Infrastructure.Mqtt;

public sealed class MqttConnectionService : BackgroundService, IMqttSubscriber
{
    private readonly IMqttClient _mqttClient;
    private readonly IOptions<MqttOptions> _options;
    private readonly ILogger<MqttConnectionService> _logger;
    private readonly ConcurrentDictionary<string, List<Func<MqttMessageReceivedEventArgs, Task>>> _handlers = new();
    // Topics that should be subscribed on every (re)connection, so a broker that
    // is down at startup does not permanently lose the subscriptions.
    private readonly ConcurrentDictionary<string, MqttQoS> _activeSubscriptions = new();
    private readonly SemaphoreSlim _connectionLock = new(1, 1);
    private volatile MqttConnectionState _state = MqttConnectionState.Disconnected;
    private int _reconnectAttempts;
    private DateTime _lastReconnectAttempt = DateTime.MinValue;
    private bool _disposed;

    public event EventHandler<MqttMessageReceivedEventArgs>? MessageReceived;

    public MqttConnectionState State => _state;
    public bool IsConnected => _mqttClient.IsConnected && _state == MqttConnectionState.Connected;

    public MqttConnectionService(
        IOptions<MqttOptions> options,
        ILogger<MqttConnectionService> logger)
    {
        _options = options;
        _logger = logger;

        var factory = new MqttFactory();
        _mqttClient = factory.CreateMqttClient();

        _mqttClient.ConnectedAsync += OnConnectedAsync;
        _mqttClient.DisconnectedAsync += OnDisconnectedAsync;
        _mqttClient.ApplicationMessageReceivedAsync += OnMessageReceivedAsync;
    }

    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        if (IsConnected)
            return;

        await _connectionLock.WaitAsync(cancellationToken);
        try
        {
            if (IsConnected)
                return;

            await InternalConnectAsync(cancellationToken);
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    public async Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        await _connectionLock.WaitAsync(cancellationToken);
        try
        {
            if (_mqttClient.IsConnected)
            {
                SetState(MqttConnectionState.Disconnected);
                await _mqttClient.DisconnectAsync(new MqttClientDisconnectOptionsBuilder().Build(), cancellationToken);
                _logger.LogInformation("MQTT client disconnected gracefully");
            }
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    public async Task SubscribeAsync(string topic, MqttQoS qos = MqttQoS.AtLeastOnce, CancellationToken cancellationToken = default)
    {
        // Record the intent first: if the broker is unreachable the subscription is
        // restored automatically once the connection comes back.
        _activeSubscriptions[topic] = qos;

        if (!IsConnected)
        {
            await ConnectAsync(cancellationToken);
        }

        var mqttQos = MapQoS(qos);
        var topicFilter = new MqttTopicFilterBuilder()
            .WithTopic(topic)
            .WithQualityOfServiceLevel(MapQoS(qos))
            .Build();

        try
        {
            await _mqttClient.SubscribeAsync(topicFilter, cancellationToken);
            _logger.LogInformation("Subscribed to topic: {Topic} (QoS: {QoS})", topic, qos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to subscribe to topic {Topic}", topic);
            throw;
        }
    }

    public async Task UnsubscribeAsync(string topic, CancellationToken cancellationToken = default)
    {
        _activeSubscriptions.TryRemove(topic, out _);

        if (!IsConnected)
            return;

        try
        {
            await _mqttClient.UnsubscribeAsync(topic, cancellationToken);
            _logger.LogInformation("Unsubscribed from topic: {Topic}", topic);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to unsubscribe from topic {Topic}", topic);
        }
    }

    private async Task RestoreSubscriptionsAsync(CancellationToken cancellationToken)
    {
        foreach (var (topic, qos) in _activeSubscriptions)
        {
            try
            {
                var topicFilter = new MqttTopicFilterBuilder()
                    .WithTopic(topic)
                    .WithQualityOfServiceLevel(MapQoS(qos))
                    .Build();

                await _mqttClient.SubscribeAsync(topicFilter, cancellationToken);
                _logger.LogInformation("Restored subscription to topic: {Topic}", topic);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to restore subscription to topic {Topic}", topic);
            }
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("MQTT Connection Service starting...");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!IsConnected)
                {
                    await TryReconnectAsync(stoppingToken);
                }

                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in MQTT connection service loop");
                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
        }

        _logger.LogInformation("MQTT Connection Service stopping...");
        await DisconnectAsync(stoppingToken);
    }

    private async Task TryReconnectAsync(CancellationToken cancellationToken)
    {
        if (_options.Value.MaxReconnectAttempts > 0 && _reconnectAttempts >= _options.Value.MaxReconnectAttempts)
        {
            _logger.LogError("Max reconnect attempts reached ({MaxAttempts}). Giving up.", _options.Value.MaxReconnectAttempts);
            SetState(MqttConnectionState.Failed);
            return;
        }

        var delay = CalculateBackoff();
        if (DateTime.UtcNow - _lastReconnectAttempt < delay)
        {
            await Task.Delay(delay - (DateTime.UtcNow - _lastReconnectAttempt), cancellationToken);
        }

        _lastReconnectAttempt = DateTime.UtcNow;
        _reconnectAttempts++;

        try
        {
            SetState(MqttConnectionState.Reconnecting);
            await InternalConnectAsync(cancellationToken);
            _reconnectAttempts = 0;
            await RestoreSubscriptionsAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Reconnection attempt {Attempt} failed", _reconnectAttempts);
            SetState(MqttConnectionState.Reconnecting);
        }
    }

    private TimeSpan CalculateBackoff()
    {
        var delay = TimeSpan.FromSeconds(_options.Value.ReconnectDelaySeconds * Math.Pow(_options.Value.ReconnectBackoffMultiplier, _reconnectAttempts));
        var maxDelay = TimeSpan.FromSeconds(_options.Value.MaxReconnectDelaySeconds);
        return delay > maxDelay ? maxDelay : delay;
    }

    private async Task InternalConnectAsync(CancellationToken cancellationToken)
    {
        var options = BuildClientOptions();

        SetState(MqttConnectionState.Connecting);
        var result = await _mqttClient.ConnectAsync(options, cancellationToken);

        if (result.ResultCode != MqttClientConnectResultCode.Success)
        {
            throw new InvalidOperationException($"MQTT connection failed: {result.ResultCode}");
        }

        _logger.LogInformation("MQTT client connected to {Host}:{Port}", _options.Value.Host, _options.Value.Port);
        SetState(MqttConnectionState.Connected);
    }

    private MqttClientOptions BuildClientOptions()
    {
        var builder = new MqttClientOptionsBuilder()
            .WithClientId($"{_options.Value.ClientId}-sub")
            .WithTcpServer(_options.Value.Host, _options.Value.Port)
            .WithCleanSession(_options.Value.CleanSession)
            .WithKeepAlivePeriod(TimeSpan.FromSeconds(_options.Value.KeepAliveSeconds));

        if (!string.IsNullOrEmpty(_options.Value.Username))
        {
            builder.WithCredentials(_options.Value.Username, _options.Value.Password);
        }

        if (_options.Value.UseTls)
        {
            builder.WithTlsOptions(o => { });
        }

        return builder.Build();
    }

    private Task OnConnectedAsync(MqttClientConnectedEventArgs args)
    {
        _logger.LogInformation("MQTT connected successfully");
        SetState(MqttConnectionState.Connected);
        return Task.CompletedTask;
    }

    private async Task OnDisconnectedAsync(MqttClientDisconnectedEventArgs args)
    {
        var wasConnected = _state == MqttConnectionState.Connected;
        SetState(MqttConnectionState.Disconnected);

        _logger.LogWarning("MQTT disconnected: {Reason}. Will attempt reconnect.", args.ReasonString ?? "Unknown");

        if (wasConnected && !args.ClientWasConnected)
        {
            _logger.LogInformation("Unexpected disconnection. Will attempt reconnect via background service.");
        }
    }

    private async Task OnMessageReceivedAsync(MqttApplicationMessageReceivedEventArgs args)
    {
        var payload = args.ApplicationMessage.PayloadSegment.Array == null || args.ApplicationMessage.PayloadSegment.Count == 0
            ? string.Empty
            : Encoding.UTF8.GetString(args.ApplicationMessage.PayloadSegment);

        var eventArgs = new MqttMessageReceivedEventArgs(
            args.ApplicationMessage.Topic,
            payload,
            MapQoS(args.ApplicationMessage.QualityOfServiceLevel),
            args.ApplicationMessage.Retain);

        MessageReceived?.Invoke(this, eventArgs);

        if (_handlers.TryGetValue(args.ApplicationMessage.Topic, out var handlers))
        {
            var tasks = handlers.Select(h => SafeInvoke(h, eventArgs));
            await Task.WhenAll(tasks);
        }
    }

    private static async Task SafeInvoke(Func<MqttMessageReceivedEventArgs, Task> handler, MqttMessageReceivedEventArgs args)
    {
        try
        {
            await handler(args);
        }
        catch (Exception)
        {
            // Log but don't throw - prevent one bad handler from crashing the message loop
        }
    }

    public void RegisterHandler(string topic, Func<MqttMessageReceivedEventArgs, Task> handler)
    {
        _handlers.AddOrUpdate(topic,
            _ => new List<Func<MqttMessageReceivedEventArgs, Task>> { handler },
            (_, list) => { list.Add(handler); return list; });
    }

    public void UnregisterHandler(string topic, Func<MqttMessageReceivedEventArgs, Task> handler)
    {
        if (_handlers.TryGetValue(topic, out var handlers))
        {
            handlers.Remove(handler);
        }
    }

    private static MqttQualityOfServiceLevel MapQoS(MqttQoS qos)
    {
        return qos switch
        {
            MqttQoS.AtMostOnce => MqttQualityOfServiceLevel.AtMostOnce,
            MqttQoS.AtLeastOnce => MqttQualityOfServiceLevel.AtLeastOnce,
            MqttQoS.ExactlyOnce => MqttQualityOfServiceLevel.ExactlyOnce,
            _ => MqttQualityOfServiceLevel.AtLeastOnce
        };
    }

    private static MqttQoS MapQoS(MqttQualityOfServiceLevel qos)
    {
        return qos switch
        {
            MqttQualityOfServiceLevel.AtMostOnce => MqttQoS.AtMostOnce,
            MqttQualityOfServiceLevel.AtLeastOnce => MqttQoS.AtLeastOnce,
            MqttQualityOfServiceLevel.ExactlyOnce => MqttQoS.ExactlyOnce,
            _ => MqttQoS.AtLeastOnce
        };
    }

    private void SetState(MqttConnectionState newState)
    {
        _state = newState;
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Stopping MQTT Connection Service...");
        await DisconnectAsync(cancellationToken);
        await base.StopAsync(cancellationToken);
    }

    public override void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        try
        {
            if (_mqttClient.IsConnected)
            {
                _mqttClient.DisconnectAsync().GetAwaiter().GetResult();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error disposing MQTT connection service");
        }
        finally
        {
            _mqttClient.Dispose();
            _connectionLock.Dispose();
        }
    }
}

public enum MqttConnectionState
{
    Disconnected = 0,
    Connecting = 1,
    Connected = 2,
    Reconnecting = 3,
    Failed = 4
}