using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SIGMA_TI_API.Application.Automation;
using SIGMA_TI_API.Application.DTOs.Telemetry;
using SIGMA_TI_API.Application.DTOs.AuditLogs;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Mqtt;
using SIGMA_TI_API.Application.Monitoring;
using SIGMA_TI_API.Application.Realtime;

namespace SIGMA_TI_API.Infrastructure.Mqtt;

public sealed class TelemetryMqttConsumer : IHostedService
{
    private readonly IMqttSubscriber _mqttSubscriber;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TelemetryMqttConsumer> _logger;

    public TelemetryMqttConsumer(
        IMqttSubscriber mqttSubscriber,
        IServiceScopeFactory scopeFactory,
        ILogger<TelemetryMqttConsumer> logger)
    {
        _mqttSubscriber = mqttSubscriber;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var topic = MqttTopics.Devices.TelemetryWildcard;

        // Attach the handler before subscribing so no message is missed, and never let
        // a broker outage abort host start-up: MqttConnectionService keeps retrying and
        // restores the subscription once the broker is reachable.
        _mqttSubscriber.MessageReceived += OnMessageReceived;

        try
        {
            await _mqttSubscriber.SubscribeAsync(topic, MqttQoSPolicy.Telemetry, cancellationToken);
            _logger.LogInformation("Telemetry MQTT consumer started, subscribed to {Topic}", topic);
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
        await _mqttSubscriber.UnsubscribeAsync(MqttTopics.Devices.TelemetryWildcard, cancellationToken);
        _logger.LogInformation("Telemetry MQTT consumer stopped");
    }

    private async void OnMessageReceived(object? sender, MqttMessageReceivedEventArgs e)
    {
        if (!MqttTopics.IsDeviceTopic(e.Topic))
            return;

        var deviceId = MqttTopics.ExtractDeviceId(e.Topic);
        if (!deviceId.HasValue)
        {
            _logger.LogWarning("Received telemetry on invalid topic: {Topic}", e.Topic);
            return;
        }

        try
        {
            var message = JsonSerializer.Deserialize<TelemetryMessage>(e.Payload, GetJsonOptions());
            if (message == null)
            {
                _logger.LogWarning("Received null telemetry message on topic {Topic}", e.Topic);
                return;
            }

            await ProcessTelemetryAsync(message, e.Topic, cancellationToken: default);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Invalid JSON in telemetry message on topic {Topic}: {Payload}", e.Topic, e.Payload);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing telemetry message on topic {Topic}", e.Topic);
        }
    }

    private async Task ProcessTelemetryAsync(TelemetryMessage message, string topic, CancellationToken cancellationToken)
    {
        if (message.DeviceId <= 0 || message.SensorId <= 0)
        {
            _logger.LogWarning("Invalid telemetry message: deviceId={DeviceId}, sensorId={SensorId}", message.DeviceId, message.SensorId);
            return;
        }

        using var scope = _scopeFactory.CreateScope();
        var deviceRepository = scope.ServiceProvider.GetRequiredService<IDeviceRepository>();
        var sensorRepository = scope.ServiceProvider.GetRequiredService<ISensorRepository>();
        var telemetryService = scope.ServiceProvider.GetRequiredService<ITelemetryService>();
        var auditLogService = scope.ServiceProvider.GetRequiredService<IAuditLogService>();
        var automationEngine = scope.ServiceProvider.GetRequiredService<IAutomationEngineService>();
        var alertEngine = scope.ServiceProvider.GetRequiredService<IAlertEngineService>();
        var realtimeEvents = scope.ServiceProvider.GetRequiredService<IRealtimeEventService>();

        var device = await deviceRepository.GetByIdAsync(message.DeviceId, cancellationToken);
        if (device == null || !device.IsActive)
        {
            _logger.LogWarning("Telemetry received for non-existent or inactive device: {DeviceId}", message.DeviceId);
            return;
        }

        var sensor = await sensorRepository.GetByIdAsync(message.SensorId, cancellationToken);
        if (sensor == null || !sensor.IsActive)
        {
            _logger.LogWarning("Telemetry received for non-existent or inactive sensor: {SensorId}", message.SensorId);
            return;
        }

        if (sensor.DeviceId != message.DeviceId)
        {
            _logger.LogWarning("Sensor {SensorId} does not belong to device {DeviceId}", message.SensorId, message.DeviceId);
            return;
        }

        var request = new CreateTelemetryReadingRequest
        {
            DeviceId = message.DeviceId,
            SensorId = message.SensorId,
            Value = message.Value,
            Unit = message.Unit
        };

        var result = await telemetryService.CreateAsync(request, cancellationToken);

        if (!result.Success)
        {
            _logger.LogWarning("Failed to save telemetry: {Error}", result.Message);
            return;
        }

        _logger.LogDebug("Telemetry saved for device {DeviceId}, sensor {SensorId}, value {Value}",
            message.DeviceId, message.SensorId, message.Value);

        await auditLogService.CreateAsync(new CreateAuditLogRequest
        {
            UserId = 0,
            Action = "TelemetryReceived",
            EntityType = "TelemetryReading",
            EntityId = result.Data?.Id ?? 0,
            Details = $"MQTT telemetry received from device {message.DeviceId}, sensor {message.SensorId}"
        }, cancellationToken);

        // Publish realtime event (after successful persistence)
        realtimeEvents.Publish(new RealtimeEvent
        {
            EventType = RealtimeEventType.TelemetryReceived,
            DeviceId = message.DeviceId,
            Payload = new TelemetryEventPayload
            {
                DeviceId = message.DeviceId,
                SensorId = message.SensorId,
                SensorType = message.SensorType,
                Value = message.Value,
                Unit = message.Unit,
                TelemetryId = result.Data?.Id
            }
        });

        // Evaluate automation rules
        try
        {
            var automationResult = await automationEngine.EvaluateAsync(
                message.DeviceId,
                message.SensorId,
                message.SensorType,
                message.Value,
                cancellationToken);

            _logger.LogDebug(
                "Automation evaluation for device {DeviceId}, sensor {SensorId}: {Evaluated} rules, {Matched} matched, {Published} commands",
                message.DeviceId, message.SensorId,
                automationResult.RulesEvaluated, automationResult.RulesMatched, automationResult.CommandsPublished);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during automation evaluation for device {DeviceId}", message.DeviceId);
        }

        // Evaluate alert thresholds
        try
        {
            var alertResult = await alertEngine.EvaluateTelemetryAsync(
                message.DeviceId,
                message.SensorId,
                message.SensorType,
                message.Value,
                cancellationToken);

            _logger.LogDebug(
                "Alert evaluation for device {DeviceId}, sensor {SensorId}: {Evaluated} rules, {Generated} alerts, {Skipped} skipped",
                message.DeviceId, message.SensorId,
                alertResult.RulesEvaluated, alertResult.AlertsGenerated, alertResult.AlertsSkippedCooldown);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during alert evaluation for device {DeviceId}", message.DeviceId);
        }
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