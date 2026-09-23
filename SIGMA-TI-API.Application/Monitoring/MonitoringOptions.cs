namespace SIGMA_TI_API.Application.Monitoring;

public sealed class MonitoringOptions
{
    public const string SectionName = "Monitoring";

    public int DeviceWarningMinutes { get; set; } = 2;
    public int DeviceOfflineMinutes { get; set; } = 5;
    public int DeviceCriticalMinutes { get; set; } = 10;

    public int SensorWarningMinutes { get; set; } = 5;
    public int SensorOfflineMinutes { get; set; } = 10;

    public int AlertCooldownMinutes { get; set; } = 5;

    public bool EnableTelemetryThresholdAlerts { get; set; } = true;
    public bool EnableDeviceOfflineAlerts { get; set; } = true;
    public bool EnableSensorOfflineAlerts { get; set; } = true;
    public bool EnableAutomationFailureAlerts { get; set; } = true;
}