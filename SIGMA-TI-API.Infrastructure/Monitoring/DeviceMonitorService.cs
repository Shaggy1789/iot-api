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

public sealed class DeviceMonitorService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DeviceMonitorService> _logger;
    private readonly MonitoringOptions _options;
    private readonly IRealtimeEventService? _realtimeEvents;
    private readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(1);
    private readonly ConcurrentDictionary<string, DateTime> _alertCooldowns = new();

    public DeviceMonitorService(
        IServiceScopeFactory scopeFactory,
        IOptions<MonitoringOptions> options,
        ILogger<DeviceMonitorService> logger,
        IRealtimeEventService? realtimeEvents = null)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _options = options.Value;
        _realtimeEvents = realtimeEvents;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Device Monitor Service starting");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CheckDevicesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in DeviceMonitorService loop");
            }

            await Task.Delay(_checkInterval, stoppingToken);
        }

        _logger.LogInformation("Device Monitor Service stopping");
    }

    public async Task CheckDevicesAsync(CancellationToken cancellationToken)
    {
        if (!_options.EnableDeviceOfflineAlerts)
        {
            return;
        }

        using var scope = _scopeFactory.CreateScope();
        var deviceRepository = scope.ServiceProvider.GetRequiredService<IDeviceRepository>();
        var alertRepository = scope.ServiceProvider.GetRequiredService<IAlertRepository>();
        var mqttPublisher = scope.ServiceProvider.GetRequiredService<IMqttPublisher>();
        var auditLogService = scope.ServiceProvider.GetRequiredService<IAuditLogService>();

        var devices = await deviceRepository.GetAllAsync(cancellationToken);
        var now = DateTime.UtcNow;

        foreach (var device in devices.Where(d => d.IsActive))
        {
            if (!device.LastSeen.HasValue)
            {
                continue;
            }

            var elapsed = now - device.LastSeen.Value;
            var elapsedMinutes = (int)elapsed.TotalMinutes;

            var (shouldAlert, severity) = GetDeviceAlertState(elapsedMinutes);
            if (!shouldAlert)
            {
                continue;
            }

            var cooldownKey = $"device_offline:{device.Id}:{severity}";
            if (IsInCooldown(cooldownKey))
            {
                _logger.LogDebug("Device offline alert for device {DeviceId} ({Severity}) skipped due to cooldown", device.Id, severity);
                continue;
            }

            var alertType = $"DeviceOffline_{severity}";
            var message = $"Device '{device.Name}' (ID: {device.Id}) has been offline for {elapsedMinutes} minutes. Last seen: {device.LastSeen.Value:yyyy-MM-dd HH:mm:ss} UTC";

            var alertCreated = await CreateAndPublishAlertAsync(
                scope,
                alertRepository,
                mqttPublisher,
                auditLogService,
                device.Id,
                0,
                alertType,
                severity,
                message,
                cancellationToken);

            if (alertCreated)
            {
                SetCooldown(cooldownKey);
                _logger.LogWarning("Device {DeviceId} ({Name}) is {Severity}: offline for {Minutes} minutes",
                    device.Id, device.Name, severity, elapsedMinutes);

                PublishDeviceStatusEvent(device.Id, "offline", severity.ToString());
            }
        }
    }

    private (bool shouldAlert, AlertSeverity severity) GetDeviceAlertState(int elapsedMinutes)
    {
        if (elapsedMinutes >= _options.DeviceCriticalMinutes)
            return (true, AlertSeverity.Critical);
        if (elapsedMinutes >= _options.DeviceOfflineMinutes)
            return (true, AlertSeverity.Warning);
        if (elapsedMinutes >= _options.DeviceWarningMinutes)
            return (true, AlertSeverity.Info);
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
                Details = $"Alert created: {alertType} ({severity}) for device {deviceId}"
            }, cancellationToken);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create alert for device {DeviceId}", deviceId);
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

    private void PublishDeviceStatusEvent(int deviceId, string status, string severity)
    {
        if (_realtimeEvents is null)
            return;

        try
        {
            _realtimeEvents.Publish(new RealtimeEvent
            {
                EventType = RealtimeEventType.DeviceStatusChanged,
                DeviceId = deviceId,
                Payload = new DeviceStatusEventPayload
                {
                    DeviceId = deviceId,
                    Status = status,
                    IsActive = false
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish device status event for device {DeviceId}", deviceId);
        }
    }

    private void SetCooldown(string key)
    {
        var duration = TimeSpan.FromMinutes(_options.AlertCooldownMinutes);
        _alertCooldowns[key] = DateTime.UtcNow.Add(duration);
    }
}