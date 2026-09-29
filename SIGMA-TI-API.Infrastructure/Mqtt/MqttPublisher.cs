using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Protocol;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Mqtt;

namespace SIGMA_TI_API.Infrastructure.Mqtt;

public sealed class MqttPublisher : IMqttPublisher, IDisposable
{
    private readonly IMqttClient _mqttClient;
    private readonly IOptions<MqttOptions> _options;
    private readonly ILogger<MqttPublisher> _logger;
    private readonly SemaphoreSlim _connectionLock = new(1, 1);
    private bool _disposed;

    public MqttPublisher(
        IOptions<MqttOptions> options,
        ILogger<MqttPublisher> logger)
    {
        _options = options;
        _logger = logger;

        var factory = new MqttFactory();
        _mqttClient = factory.CreateMqttClient();

        _mqttClient.DisconnectedAsync += OnDisconnectedAsync;
    }

    public async Task PublishAsync(
        string topic,
        object payload,
        MqttQoS qos = MqttQoS.AtLeastOnce,
        bool retain = false,
        CancellationToken cancellationToken = default)
    {
        var json = JsonSerializer.Serialize(payload, GetJsonOptions());
        await PublishRawAsync(topic, json, qos, retain, cancellationToken);
    }

    public async Task PublishAsync<T>(
        string topic,
        T payload,
        MqttQoS qos = MqttQoS.AtLeastOnce,
        bool retain = false,
        CancellationToken cancellationToken = default)
        where T : class
    {
        var json = JsonSerializer.Serialize(payload, GetJsonOptions());
        await PublishRawAsync(topic, json, qos, retain, cancellationToken);
    }

    private async Task PublishRawAsync(
        string topic,
        string payload,
        MqttQoS qos,
        bool retain,
        CancellationToken cancellationToken)
    {
        if (!_mqttClient.IsConnected)
        {
            await EnsureConnectedAsync(cancellationToken);
        }

        var mqttQos = MapQoS(qos);
        var message = new MqttApplicationMessageBuilder()
            .WithTopic(topic)
            .WithPayload(payload)
            .WithQualityOfServiceLevel(mqttQos)
            .WithRetainFlag(retain)
            .Build();

        try
        {
            var result = await _mqttClient.PublishAsync(message, cancellationToken);
            if (result.ReasonCode != MqttClientPublishReasonCode.Success)
            {
                _logger.LogWarning("MQTT publish failed for topic {Topic}: {ReasonCode}", topic, result.ReasonCode);
                throw new InvalidOperationException($"MQTT publish failed: {result.ReasonCode}");
            }

            _logger.LogDebug("Published to {Topic} (QoS: {QoS}, Retain: {Retain})", topic, qos, retain);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error publishing to MQTT topic {Topic}", topic);
            throw;
        }
    }

    private async Task EnsureConnectedAsync(CancellationToken cancellationToken)
    {
        if (_mqttClient.IsConnected)
            return;

        await _connectionLock.WaitAsync(cancellationToken);
        try
        {
            if (!_mqttClient.IsConnected)
            {
                await ConnectAsync(cancellationToken);
            }
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    private async Task ConnectAsync(CancellationToken cancellationToken)
    {
        var options = BuildClientOptions();
        var result = await _mqttClient.ConnectAsync(options, cancellationToken);

        if (result.ResultCode != MqttClientConnectResultCode.Success)
        {
            _logger.LogError("MQTT connection failed: {ReasonCode}", result.ResultCode);
            throw new InvalidOperationException($"MQTT connection failed: {result.ResultCode}");
        }

        _logger.LogInformation("MQTT client connected to {Host}:{Port}", _options.Value.Host, _options.Value.Port);
    }

    private MqttClientOptions BuildClientOptions()
    {
        var builder = new MqttClientOptionsBuilder()
            .WithClientId($"{_options.Value.ClientId}-pub")
            .WithTcpServer(_options.Value.Host, _options.Value.Port)
            .WithCleanSession(_options.Value.CleanSession)
            .WithKeepAlivePeriod(TimeSpan.FromSeconds(_options.Value.KeepAliveSeconds));

        if (!string.IsNullOrEmpty(_options.Value.Username))
        {
            builder.WithCredentials(_options.Value.Username, _options.Value.Password);
        }

        if (_options.Value.UseTls)
        {
            // TLS configuration simplified - detailed cert handling can be added later
            builder.WithTlsOptions(o => { });
        }

        return builder.Build();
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

    private static JsonSerializerOptions GetJsonOptions()
    {
        return new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };
    }

    private Task OnDisconnectedAsync(MqttClientDisconnectedEventArgs args)
    {
        _logger.LogWarning("MQTT client disconnected: {Reason}", args.ClientWasConnected ? "Unexpected" : "Clean");
        return Task.CompletedTask;
    }

    public void Dispose()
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
            _logger.LogError(ex, "Error disposing MQTT publisher");
        }
        finally
        {
            _mqttClient.Dispose();
            _connectionLock.Dispose();
        }
    }
}