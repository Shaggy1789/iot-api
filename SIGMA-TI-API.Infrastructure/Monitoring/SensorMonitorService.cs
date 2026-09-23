using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SIGMA_TI_API.Application.DTOs.AuditLogs;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Monitoring;
using SIGMA_TI_API.Application.Mqtt;
using SIGMA_TI_API.Application.Realtime;
using SIGMA_TI_API.Domain.Entities;
using SIGMA_TI_API.Domain.Enums;

namespace SIGMA_TI_API.Infrastructure.Monitoring;

public sealed class SensorMonitorService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SensorMonitorService> _logger;
    private readonly MonitoringOptions _options;
    private readonly IRealtimeEventService? _realtimeEvents;
    private readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(2);
    private readonly ConcurrentDictionary<string, DateTime> _alertCooldowns = new();

    public SensorMonitorService(
        IServiceScopeFactory scopeFactory,
        IOptions<MonitoringOptions> options,
        ILogger<SensorMonitorService> logger,
        IRealtimeEventService? realtimeEvents = null)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _options = options.Value;
        _realtimeEvents = realtimeEvents;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Sensor Monitor Service starting");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CheckSensorsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in SensorMonitorService loop");
            }

            await Task.Delay(_checkInterval, stoppingToken);
        }

        _logger.LogInformation("Sensor Monitor Service stopping");
    }

    public async Task CheckSensorsAsync(CancellationToken cancellationToken)
    {
        if (!_options.EnableSensorOfflineAlerts)
        {
            return;
        }

        using var scope = _scopeFactory.CreateScope();
        var sensorRepository = scope.ServiceProvider.GetRequiredService<ISensorRepository>();
        var telemetryRepository = scope.ServiceProvider.GetRequiredService<ITelemetryRepository>();
        var alertRepository = scope.ServiceProvider.GetRequiredService<IAlertRepository>();
        var mqttPublisher = scope.ServiceProvider.GetRequiredService<IMqttPublisher>();
        var auditLogService = scope.ServiceProvider.GetRequiredService<IAuditLogService>();

        var sensors = await sensorRepository.GetAllAsync(cancellationToken);
        var now = DateTime.UtcNow;

        foreach (var sensor in sensors.Where(s => s.IsActive))
        {
            var lastReading = await telemetryRepository.GetLatestBySensorIdAsync(sensor.Id, cancellationToken);
            if (lastReading == null)
            {
                _logger.LogDebug("No telemetry found for sensor {SensorId}", sensor.Id);
                continue;
            }

            var elapsed = now - lastReading.Timestamp;
            var elapsedMinutes = (int)elapsed.TotalMinutes;

            var (shouldAlert, severity) = GetSensorAlertState(elapsedMinutes);
            if (!shouldAlert)
            {
                continue;
            }

            var cooldownKey = $"sensor_offline:{sensor.Id}:{severity}";
            if (IsInCooldown(cooldownKey))
            {
                _logger.LogDebug("Sensor offline alert for sensor {SensorId} ({Severity}) skipped due to cooldown", sensor.Id, severity);
                continue;
            }

            var deviceRepository = scope.ServiceProvider.GetRequiredService<IDeviceRepository>();
            var device = await deviceRepository.GetByIdAsync(sensor.DeviceId, cancellationToken);

            if (device == null)
            {
                _logger.LogWarning("Device {DeviceId} not found for sensor {SensorId}", sensor.DeviceId, sensor.Id);
                continue;
            }

            var alertType = $"SensorOffline_{severity}";
            var message = $"Sensor '{sensor.Name}' (ID: {sensor.Id}) of type '{sensor.SensorType}' on device '{device.Name}' (ID: {device.Id}) has not reported data for {elapsedMinutes} minutes. Last reading: {lastReading.Timestamp:yyyy-MM-dd HH:mm:ss} UTC with value {lastReading.Value} {lastReading.Unit ?? string.Empty}";

            var alertCreated = await CreateAndPublishAlertAsync(
                scope,
                alertRepository,
                mqttPublisher,
                auditLogService,
                sensor.DeviceId,
                sensor.Id,
                alertType,
                severity,
                message,
                cancellationToken);

            if (alertCreated)
            {
                SetCooldown(cooldownKey);
                _logger.LogWarning("Sensor {SensorId} ({Name}) on device {DeviceId} is {Severity}: no data for {Minutes} minutes",
                    sensor.Id, sensor.Name, sensor.DeviceId, severity, elapsedMinutes);

                PublishSensorStatusEvent(sensor.Id, sensor.DeviceId, "silent", elapsedMinutes);
            }
        }
    }

    private (bool shouldAlert, AlertSeverity severity) GetSensorAlertState(int elapsedMinutes)
    {
        if (elapsedMinutes >= _options.SensorOfflineMinutes)
            return (true, AlertSeverity.Critical);
        if (elapsedMinutes >= _options.SensorWarningMinutes)
            return (true, AlertSeverity.Warning);
        return (false, AlertSeverity.Info);
    }

    private async Task<bool> CreateAndPublishAlertAsync(
        IServiceScope scope,
        IAlertRepository alertRepository,
        IMqttPublisher mqttPublisher,
        IAuditLogService auditLogService,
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

            await alertRepository.AddAsync(alert, cancellationToken);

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
            await mqttPublisher.PublishAsync(
                topic,
                alertMessage,
                MqttQoSPolicy.Alerts,
                retain: false,
                cancellationToken);

            await auditLogService.CreateAsync(new CreateAuditLogRequest
            {
                UserId = 0,
                Action = "AlertCreated",
                EntityType = "Alert",
                EntityId = alert.Id,
                Details = $"Alert created: {alertType} ({severity}) for sensor {sensorId} on device {deviceId}"
            }, cancellationToken);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create alert for sensor {SensorId}", sensorId);
            return false;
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

    private void PublishSensorStatusEvent(int sensorId, int deviceId, string status, int silentMinutes)
    {
        if (_realtimeEvents is null)
            return;

        try
        {
            _realtimeEvents.Publish(new RealtimeEvent
            {
                EventType = RealtimeEventType.SensorStatusChanged,
                DeviceId = deviceId,
                Payload = new SensorStatusEventPayload
                {
                    SensorId = sensorId,
                    DeviceId = deviceId,
                    Status = status,
                    SilentMinutes = silentMinutes
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish sensor status event for sensor {SensorId}", sensorId);
        }
    }

    private void SetCooldown(string key)
    {
        var duration = TimeSpan.FromMinutes(_options.AlertCooldownMinutes);
        _alertCooldowns[key] = DateTime.UtcNow.Add(duration);
    }
}