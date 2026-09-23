using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SIGMA_TI_API.Application.DTOs.AuditLogs;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Mqtt;
using SIGMA_TI_API.Application.Realtime;
using SIGMA_TI_API.Domain.Entities;
using SIGMA_TI_API.Domain.Enums;

namespace SIGMA_TI_API.Application.Monitoring;

public interface IAlertEngineService
{
    Task<EvaluateTelemetryResult> EvaluateTelemetryAsync(
        int deviceId,
        int sensorId,
        string sensorType,
        decimal value,
        CancellationToken cancellationToken = default);

    Task<CreateFailureAlertResult> CreateAutomationFailureAlertAsync(
        int deviceId,
        int ruleId,
        string ruleName,
        string errorMessage,
        CancellationToken cancellationToken = default);
}

public sealed record EvaluateTelemetryResult
{
    public int RulesEvaluated { get; set; }
    public int AlertsGenerated { get; set; }
    public int AlertsSkippedCooldown { get; set; }
    public List<AlertGenerationResult> GeneratedAlerts { get; set; } = new();
}

public sealed record AlertGenerationResult
{
    public string AlertType { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool Created { get; set; }
    public bool Published { get; set; }
    public bool SkippedCooldown { get; set; }
    public string? Error { get; set; }
}

public sealed record CreateFailureAlertResult
{
    public bool Created { get; set; }
    public int? AlertId { get; set; }
    public string? Error { get; set; }
}

public sealed class AlertEngineService : IAlertEngineService
{
    private readonly IAlertRepository _alertRepository;
    private readonly ITelemetryRepository _telemetryRepository;
    private readonly IDeviceRepository _deviceRepository;
    private readonly ISensorRepository _sensorRepository;
    private readonly IMqttPublisher _mqttPublisher;
    private readonly IAuditLogService _auditLogService;
    private readonly IRealtimeEventService? _realtimeEvents;
    private readonly IOptions<MonitoringOptions> _monitoringOptions;
    private readonly IOptions<AlertThresholdsOptions> _alertThresholdsOptions;
    private readonly ILogger<AlertEngineService> _logger;
    private readonly ConcurrentDictionary<string, DateTime> _alertCooldowns = new();

    public AlertEngineService(
        IAlertRepository alertRepository,
        ITelemetryRepository telemetryRepository,
        IDeviceRepository deviceRepository,
        ISensorRepository sensorRepository,
        IMqttPublisher mqttPublisher,
        IAuditLogService auditLogService,
        IOptions<MonitoringOptions> monitoringOptions,
        IOptions<AlertThresholdsOptions> alertThresholdsOptions,
        ILogger<AlertEngineService> logger,
        IRealtimeEventService? realtimeEvents = null)
    {
        _alertRepository = alertRepository;
        _telemetryRepository = telemetryRepository;
        _deviceRepository = deviceRepository;
        _sensorRepository = sensorRepository;
        _mqttPublisher = mqttPublisher;
        _auditLogService = auditLogService;
        _realtimeEvents = realtimeEvents;
        _monitoringOptions = monitoringOptions;
        _alertThresholdsOptions = alertThresholdsOptions;
        _logger = logger;
    }

    public async Task<EvaluateTelemetryResult> EvaluateTelemetryAsync(
        int deviceId,
        int sensorId,
        string sensorType,
        decimal value,
        CancellationToken cancellationToken = default)
    {
        var result = new EvaluateTelemetryResult();

        if (!_monitoringOptions.Value.EnableTelemetryThresholdAlerts)
        {
            _logger.LogDebug("Telemetry threshold alerts are disabled");
            return result;
        }

        var thresholds = _alertThresholdsOptions.Value.Rules
            .Where(r => r.Enabled && string.Equals(r.SensorType, sensorType, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (!thresholds.Any())
        {
            _logger.LogDebug("No threshold rules configured for sensor type {SensorType}", sensorType);
            return result;
        }

        var device = await _deviceRepository.GetByIdAsync(deviceId, cancellationToken);
        if (device == null || !device.IsActive)
        {
            _logger.LogWarning("Device {DeviceId} not found or inactive for threshold evaluation", deviceId);
            return result;
        }

        var sensor = await _sensorRepository.GetByIdAsync(sensorId, cancellationToken);
        if (sensor == null || !sensor.IsActive)
        {
            _logger.LogWarning("Sensor {SensorId} not found or inactive for threshold evaluation", sensorId);
            return result;
        }

        if (sensor.DeviceId != deviceId)
        {
            _logger.LogWarning("Sensor {SensorId} does not belong to device {DeviceId}", sensorId, deviceId);
            return result;
        }

        foreach (var threshold in thresholds)
        {
            var fieldValue = GetFieldValue(sensor, value, threshold.Field);
            if (!fieldValue.HasValue)
            {
                _logger.LogDebug("Could not get field {Field} for sensor {SensorId}", threshold.Field, sensorId);
                continue;
            }

            result.RulesEvaluated++;

            var severity = EvaluateThreshold(fieldValue.Value, threshold);
            if (severity == null)
            {
                continue;
            }

            result.GeneratedAlerts.Add(new AlertGenerationResult
            {
                AlertType = $"{sensorType}_{severity.Value}",
                Severity = severity.Value.ToString(),
                Message = FormatMessage(severity.Value, threshold, fieldValue.Value)
            });

            var cooldownKey = $"{deviceId}:{sensorId}:{threshold.SensorType}:{severity.Value}";
            if (IsInCooldown(cooldownKey))
            {
                result.AlertsSkippedCooldown++;
                _logger.LogDebug("Alert for {Key} skipped due to cooldown", cooldownKey);
                continue;
            }

            var alertCreated = await CreateAlertAsync(
                deviceId,
                sensorId,
                $"{threshold.SensorType}_{severity.Value}",
                severity.Value,
                FormatMessage(severity.Value, threshold, fieldValue.Value),
                cancellationToken);

            if (alertCreated)
            {
                result.AlertsGenerated++;
                SetCooldown(cooldownKey);
            }
        }

        return result;
    }

    public async Task<CreateFailureAlertResult> CreateAutomationFailureAlertAsync(
        int deviceId,
        int ruleId,
        string ruleName,
        string errorMessage,
        CancellationToken cancellationToken = default)
    {
        if (!_monitoringOptions.Value.EnableAutomationFailureAlerts)
        {
            return new CreateFailureAlertResult { Created = false };
        }

        var cooldownKey = $"automation_failure:{deviceId}:{ruleId}";
        if (IsInCooldown(cooldownKey))
        {
            _logger.LogDebug("Automation failure alert for rule {RuleId} skipped due to cooldown", ruleId);
            return new CreateFailureAlertResult { Created = false };
        }

        try
        {
            var alert = new Alert
            {
                DeviceId = deviceId,
                SensorId = 0,
                AlertType = "AutomationFailure",
                Severity = AlertSeverity.Warning,
                Message = $"Automation rule '{ruleName}' (ID: {ruleId}) failed: {errorMessage}",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _alertRepository.AddAsync(alert, cancellationToken);

            var alertMessage = new AlertMessage
            {
                MessageType = "Alert",
                Timestamp = DateTime.UtcNow,
                DeviceId = deviceId,
                SensorId = 0,
                AlertType = "AutomationFailure",
                Severity = AlertSeverity.Warning,
                Message = $"Automation rule '{ruleName}' (ID: {ruleId}) failed: {errorMessage}"
            };

            var topic = MqttTopics.Devices.Alerts(deviceId);
            await _mqttPublisher.PublishAsync(
                topic,
                alertMessage,
                MqttQoSPolicy.Alerts,
                retain: false,
                CancellationToken.None);

            await _auditLogService.CreateAsync(new CreateAuditLogRequest
            {
                UserId = 0,
                Action = "AutomationFailureAlert",
                EntityType = "Alert",
                EntityId = alert.Id,
                Details = $"Automation failure alert generated for rule {ruleName} (ID: {ruleId}) on device {deviceId}"
            }, cancellationToken);

            PublishAlertEvent(alert);

            SetCooldown(cooldownKey);

            _logger.LogWarning("Automation failure alert created for rule {RuleName} (ID: {RuleId}) on device {DeviceId}: {Error}",
                ruleName, ruleId, deviceId, errorMessage);

            return new CreateFailureAlertResult { Created = true, AlertId = alert.Id };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create automation failure alert for rule {RuleId}", ruleId);
            return new CreateFailureAlertResult { Created = false, Error = ex.Message };
        }
    }

    private decimal? GetFieldValue(Sensor sensor, decimal telemetryValue, string field)
    {
        return field.ToLowerInvariant() switch
        {
            "value" => telemetryValue,
            "minvalue" => sensor.MinValue,
            "maxvalue" => sensor.MaxValue,
            _ => null
        };
    }

    private AlertSeverity? EvaluateThreshold(decimal value, AlertThresholdRule threshold)
    {
        AlertSeverity? result = threshold.Operator switch
        {
            ">" => value > threshold.CriticalThreshold ? AlertSeverity.Critical :
                   value > threshold.WarningThreshold ? AlertSeverity.Warning : null,
            ">=" => value >= threshold.CriticalThreshold ? AlertSeverity.Critical :
                    value >= threshold.WarningThreshold ? AlertSeverity.Warning : null,
            "<" => value < threshold.CriticalThreshold ? AlertSeverity.Critical :
                   value < threshold.WarningThreshold ? AlertSeverity.Warning : null,
            "<=" => value <= threshold.CriticalThreshold ? AlertSeverity.Critical :
                    value <= threshold.WarningThreshold ? AlertSeverity.Warning : null,
            "==" => value == threshold.CriticalThreshold ? AlertSeverity.Critical :
                    value == threshold.WarningThreshold ? AlertSeverity.Warning : null,
            "!=" => value != threshold.CriticalThreshold ? AlertSeverity.Critical :
                    value != threshold.WarningThreshold ? AlertSeverity.Warning : null,
            _ => null
        };

        return result;
    }

    private string FormatMessage(AlertSeverity severity, AlertThresholdRule threshold, decimal value)
    {
        var template = severity == AlertSeverity.Critical ? threshold.CriticalMessage : threshold.WarningMessage;
        return template
            .Replace("{Value}", value.ToString("F2"))
            .Replace("{WarningThreshold}", threshold.WarningThreshold.ToString("F2"))
            .Replace("{CriticalThreshold}", threshold.CriticalThreshold.ToString("F2"));
    }

    private async Task<bool> CreateAlertAsync(
        int deviceId,
        int sensorId,
        string alertType,
        AlertSeverity severity,
        string message,
        CancellationToken cancellationToken)
    {
        try
        {
            var alert = new Alert
            {
                DeviceId = deviceId,
                SensorId = sensorId,
                AlertType = alertType,
                Severity = severity,
                Message = message,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _alertRepository.AddAsync(alert, cancellationToken);

            var alertMessage = new AlertMessage
            {
                MessageType = "Alert",
                Timestamp = DateTime.UtcNow,
                DeviceId = deviceId,
                SensorId = sensorId,
                AlertType = alertType,
                Severity = severity,
                Message = message
            };

            var topic = MqttTopics.Devices.Alerts(deviceId);
            await _mqttPublisher.PublishAsync(
                topic,
                alertMessage,
                MqttQoSPolicy.Alerts,
                retain: false,
                cancellationToken);

            await _auditLogService.CreateAsync(new CreateAuditLogRequest
            {
                UserId = 0,
                Action = "AlertCreated",
                EntityType = "Alert",
                EntityId = alert.Id,
                Details = $"Alert created: {alertType} ({severity}) for device {deviceId}, sensor {sensorId}"
            }, cancellationToken);

            PublishAlertEvent(alert);

            _logger.LogInformation("Alert created: {AlertType} ({Severity}) for device {DeviceId}, sensor {SensorId}: {Message}",
                alertType, severity, deviceId, sensorId, message);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create alert for device {DeviceId}, sensor {SensorId}", deviceId, sensorId);
            return false;
        }
    }

    private void PublishAlertEvent(Alert alert)
    {
        if (_realtimeEvents is null)
            return;

        try
        {
            _realtimeEvents.Publish(new RealtimeEvent
            {
                EventType = RealtimeEventType.AlertCreated,
                DeviceId = alert.DeviceId,
                Payload = new AlertEventPayload
                {
                    AlertId = alert.Id,
                    DeviceId = alert.DeviceId,
                    SensorId = alert.SensorId,
                    AlertType = alert.AlertType,
                    Severity = alert.Severity.ToString(),
                    Message = alert.Message ?? string.Empty
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish realtime alert event for device {DeviceId}", alert.DeviceId);
        }
    }

    private bool IsInCooldown(string key)
    {
        if (_alertCooldowns.TryGetValue(key, out var expiry))
        {
            if (DateTime.UtcNow < expiry)
                return true;

            _alertCooldowns.TryRemove(key, out _);
        }
        return false;
    }

    private void SetCooldown(string key)
    {
        var duration = TimeSpan.FromMinutes(_monitoringOptions.Value.AlertCooldownMinutes);
        _alertCooldowns[key] = DateTime.UtcNow.Add(duration);
    }
}