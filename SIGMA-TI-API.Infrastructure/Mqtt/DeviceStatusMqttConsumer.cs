using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SIGMA_TI_API.Application.DTOs.AuditLogs;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Mqtt;
using SIGMA_TI_API.Application.Realtime;
using SIGMA_TI_API.Domain.Entities;

namespace SIGMA_TI_API.Infrastructure.Mqtt;

public sealed class DeviceStatusMqttConsumer : IHostedService
{
    private readonly IMqttSubscriber _mqttSubscriber;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DeviceStatusMqttConsumer> _logger;

    public DeviceStatusMqttConsumer(
        IMqttSubscriber mqttSubscriber,
        IServiceScopeFactory scopeFactory,
        ILogger<DeviceStatusMqttConsumer> logger)
    {
        _mqttSubscriber = mqttSubscriber;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var topic = MqttTopics.Devices.StatusWildcard;

        // Attach the handler before subscribing so no message is missed, and never let
        // a broker outage abort host start-up: MqttConnectionService keeps retrying and
        // restores the subscription once the broker is reachable.
        _mqttSubscriber.MessageReceived += OnMessageReceived;

        try
        {
            await _mqttSubscriber.SubscribeAsync(topic, MqttQoSPolicy.Status, cancellationToken);
            _logger.LogInformation("Device Status MQTT consumer started, subscribed to {Topic}", topic);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "Broker unavailable while subscribing to {Topic}; will retry in the background. " +
                "The API will continue running.", topic);
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _mqttSubscriber.MessageReceived -= OnMessageReceived;
        await _mqttSubscriber.UnsubscribeAsync(MqttTopics.Devices.StatusWildcard, cancellationToken);
        _logger.LogInformation("Device Status MQTT consumer stopped");
    }

    private async void OnMessageReceived(object? sender, MqttMessageReceivedEventArgs e)
    {
        if (!MqttTopics.IsDeviceTopic(e.Topic))
            return;

        var subTopic = MqttTopics.ExtractSubTopic(e.Topic);
        if (subTopic != "status")
            return;

        var deviceId = MqttTopics.ExtractDeviceId(e.Topic);
        if (!deviceId.HasValue)
        {
            _logger.LogWarning("Received status on invalid topic: {Topic}", e.Topic);
            return;
        }

        try
        {
            var message = JsonSerializer.Deserialize<DeviceStatusMessage>(e.Payload, GetJsonOptions());
            if (message == null)
            {
                _logger.LogWarning("Received null status message on topic {Topic}", e.Topic);
                return;
            }

            await ProcessStatusAsync(message, e.Topic, cancellationToken: default);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Invalid JSON in status message on topic {Topic}: {Payload}", e.Topic, e.Payload);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing status message on topic {Topic}", e.Topic);
        }
    }

    private async Task ProcessStatusAsync(DeviceStatusMessage message, string topic, CancellationToken cancellationToken)
    {
        if (message.DeviceId <= 0)
        {
            _logger.LogWarning("Invalid status message: deviceId={DeviceId}", message.DeviceId);
            return;
        }

        using var scope = _scopeFactory.CreateScope();
        var deviceRepository = scope.ServiceProvider.GetRequiredService<IDeviceRepository>();
        var auditLogService = scope.ServiceProvider.GetRequiredService<IAuditLogService>();
        var realtimeEvents = scope.ServiceProvider.GetRequiredService<IRealtimeEventService>();

        var device = await deviceRepository.GetByIdAsync(message.DeviceId, cancellationToken);
        if (device == null)
        {
            _logger.LogWarning("Status received for non-existent device: {DeviceId}", message.DeviceId);
            return;
        }

        var previousStatus = device.IsActive;
        var statusChanged = false;

        if (!string.IsNullOrWhiteSpace(message.Status))
        {
            var isActive = message.Status.Equals("online", StringComparison.OrdinalIgnoreCase) ||
                          message.Status.Equals("connected", StringComparison.OrdinalIgnoreCase);
            if (device.IsActive != isActive)
            {
                device.IsActive = isActive;
                statusChanged = true;
            }
        }

        device.LastSeen = DateTime.UtcNow;

        if (!string.IsNullOrWhiteSpace(message.FirmwareVersion))
        {
            device.FirmwareVersion = message.FirmwareVersion;
        }

        if (message.Uptime.HasValue)
        {
            device.Uptime = message.Uptime.Value;
        }

        if (!string.IsNullOrWhiteSpace(message.IpAddress))
        {
            device.IpAddress = message.IpAddress;
        }

        device.UpdatedAt = DateTime.UtcNow;

        await deviceRepository.UpdateAsync(device, cancellationToken);

        if (statusChanged)
        {
            _logger.LogInformation("Device {DeviceId} status changed to {Status}", message.DeviceId, message.Status);

            await auditLogService.CreateAsync(new CreateAuditLogRequest
            {
                UserId = 0,
                Action = "DeviceStatusChanged",
                EntityType = "Device",
                EntityId = message.DeviceId,
                Details = $"Device status changed to {message.Status} via MQTT"
            }, cancellationToken);

            realtimeEvents.Publish(new RealtimeEvent
            {
                EventType = RealtimeEventType.DeviceStatusChanged,
                DeviceId = message.DeviceId,
                Payload = new DeviceStatusEventPayload
                {
                    DeviceId = message.DeviceId,
                    Status = message.Status,
                    FirmwareVersion = message.FirmwareVersion,
                    Uptime = message.Uptime,
                    IpAddress = message.IpAddress,
                    IsActive = device.IsActive
                }
            });
        }

        _logger.LogDebug("Device {DeviceId} status updated via MQTT: {Status}", message.DeviceId, message.Status);
    }

    private static JsonSerializerOptions GetJsonOptions()
    {
        return new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };
    }
}