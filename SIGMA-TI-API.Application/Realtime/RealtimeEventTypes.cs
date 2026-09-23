namespace SIGMA_TI_API.Application.Realtime;

/// <summary>
/// Strongly-typed realtime event types. No magic strings in producers.
/// </summary>
public enum RealtimeEventType
{
    TelemetryReceived,
    AlertCreated,
    DeviceStatusChanged,
    SensorStatusChanged,
    AutomationExecuted,
    AutomationFailed
}

/// <summary>
/// Maps event types to SSE <c>event:</c> names compatible with EventSource.
/// </summary>
public static class RealtimeEventNames
{
    public const string Telemetry = "telemetry";
    public const string Alert = "alert";
    public const string DeviceStatus = "device-status";
    public const string SensorStatus = "sensor-status";
    public const string Automation = "automation";
    public const string AutomationFailed = "automation-failed";

    public static string For(RealtimeEventType type) => type switch
    {
        RealtimeEventType.TelemetryReceived => Telemetry,
        RealtimeEventType.AlertCreated => Alert,
        RealtimeEventType.DeviceStatusChanged => DeviceStatus,
        RealtimeEventType.SensorStatusChanged => SensorStatus,
        RealtimeEventType.AutomationExecuted => Automation,
        RealtimeEventType.AutomationFailed => AutomationFailed,
        _ => "unknown"
    };

    public static RealtimeEventType? FromName(string? name) => name?.Trim().ToLowerInvariant() switch
    {
        Telemetry => RealtimeEventType.TelemetryReceived,
        Alert => RealtimeEventType.AlertCreated,
        DeviceStatus => RealtimeEventType.DeviceStatusChanged,
        SensorStatus => RealtimeEventType.SensorStatusChanged,
        Automation => RealtimeEventType.AutomationExecuted,
        AutomationFailed => RealtimeEventType.AutomationFailed,
        _ => null
    };
}
