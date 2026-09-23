namespace SIGMA_TI_API.Application.Realtime;

/// <summary>
/// Envelope for all realtime events streamed over SSE.
/// Payloads are UI-safe DTOs — never EF entities or secrets.
/// </summary>
public sealed class RealtimeEvent
{
    public string EventId { get; init; } = Guid.NewGuid().ToString("N");
    public RealtimeEventType EventType { get; init; }
    public int? DeviceId { get; init; }
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public object Payload { get; init; } = new object();

    public string SseEventName => RealtimeEventNames.For(EventType);
}

// ---- Payload DTOs (UI-safe, no secrets, no EF entities) ----

public sealed class TelemetryEventPayload
{
    public int DeviceId { get; init; }
    public int SensorId { get; init; }
    public string SensorType { get; init; } = string.Empty;
    public decimal Value { get; init; }
    public string? Unit { get; init; }
    public int? TelemetryId { get; init; }
}

public sealed class AlertEventPayload
{
    public int AlertId { get; init; }
    public int DeviceId { get; init; }
    public int SensorId { get; init; }
    public string AlertType { get; init; } = string.Empty;
    public string Severity { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
}

public sealed class DeviceStatusEventPayload
{
    public int DeviceId { get; init; }
    public string Status { get; init; } = string.Empty;
    public string? FirmwareVersion { get; init; }
    public long? Uptime { get; init; }
    public string? IpAddress { get; init; }
    public bool IsActive { get; init; }
}

public sealed class SensorStatusEventPayload
{
    public int SensorId { get; init; }
    public int DeviceId { get; init; }
    public string Status { get; init; } = string.Empty;
    public int SilentMinutes { get; init; }
}

public sealed class AutomationEventPayload
{
    public int DeviceId { get; init; }
    public int RuleId { get; init; }
    public string RuleName { get; init; } = string.Empty;
    public int? ActuatorId { get; init; }
    public string? Action { get; init; }
    public string? CommandId { get; init; }
    public bool Success { get; init; }
    public string? Error { get; init; }
}
