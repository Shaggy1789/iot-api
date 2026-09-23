using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using SIGMA_TI_API.Domain.Enums;

namespace SIGMA_TI_API.Application.Mqtt;

public abstract record MqttMessageBase
{
    [Required]
    public string MessageType { get; init; } = string.Empty;

    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}

public record TelemetryMessage : MqttMessageBase
{
    public TelemetryMessage()
    {
        MessageType = "Telemetry";
    }

    [Required]
    [JsonPropertyName("deviceId")]
    public int DeviceId { get; init; }

    [Required]
    [JsonPropertyName("sensorId")]
    public int SensorId { get; init; }

    [Required]
    [JsonPropertyName("sensorType")]
    [StringLength(50)]
    public string SensorType { get; init; } = string.Empty;

    [Required]
    [JsonPropertyName("value")]
    public decimal Value { get; init; }

    [JsonPropertyName("unit")]
    [StringLength(20)]
    public string? Unit { get; init; }
}

public record DeviceStatusMessage : MqttMessageBase
{
    public DeviceStatusMessage()
    {
        MessageType = "DeviceStatus";
    }

    [Required]
    [JsonPropertyName("deviceId")]
    public int DeviceId { get; init; }

    [Required]
    [JsonPropertyName("status")]
    [StringLength(50)]
    public string Status { get; init; } = string.Empty;

    [JsonPropertyName("firmwareVersion")]
    [StringLength(50)]
    public string? FirmwareVersion { get; init; }

    [JsonPropertyName("uptime")]
    public long? Uptime { get; init; }

    [JsonPropertyName("ipAddress")]
    [StringLength(45)]
    public string? IpAddress { get; init; }

    [JsonPropertyName("metadata")]
    public Dictionary<string, string>? Metadata { get; init; }
}

public record DeviceCommandMessage : MqttMessageBase
{
    public DeviceCommandMessage()
    {
        MessageType = "DeviceCommand";
    }

    [Required]
    [JsonPropertyName("commandId")]
    public string CommandId { get; init; } = Guid.NewGuid().ToString();

    [Required]
    [JsonPropertyName("deviceId")]
    public int DeviceId { get; init; }

    [Required]
    [JsonPropertyName("actuatorId")]
    public int ActuatorId { get; init; }

    [Required]
    [JsonPropertyName("action")]
    [StringLength(50)]
    public string Action { get; init; } = string.Empty;

    [JsonPropertyName("parameters")]
    public Dictionary<string, object>? Parameters { get; init; }

    [Required]
    [JsonPropertyName("requestedBy")]
    [StringLength(100)]
    public string RequestedBy { get; init; } = string.Empty;
}

public record DeviceCommandResponseMessage : MqttMessageBase
{
    public DeviceCommandResponseMessage()
    {
        MessageType = "DeviceCommandResponse";
    }

    [Required]
    [JsonPropertyName("commandId")]
    public string CommandId { get; init; } = string.Empty;

    [Required]
    [JsonPropertyName("deviceId")]
    public int DeviceId { get; init; }

    [Required]
    [JsonPropertyName("success")]
    public bool Success { get; init; }

    [JsonPropertyName("message")]
    [StringLength(500)]
    public string? Message { get; init; }

    [JsonPropertyName("data")]
    public Dictionary<string, object>? Data { get; init; }
}

public record AlertMessage : MqttMessageBase
{
    public AlertMessage()
    {
        MessageType = "Alert";
    }

    [Required]
    [JsonPropertyName("deviceId")]
    public int DeviceId { get; init; }

    [JsonPropertyName("sensorId")]
    public int? SensorId { get; init; }

    [Required]
    [JsonPropertyName("alertType")]
    [StringLength(100)]
    public string AlertType { get; init; } = string.Empty;

    [Required]
    [JsonPropertyName("severity")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public AlertSeverity Severity { get; init; }

    [JsonPropertyName("message")]
    [StringLength(1000)]
    public string? Message { get; init; }

    [JsonPropertyName("value")]
    public decimal? Value { get; init; }

    [JsonPropertyName("threshold")]
    public decimal? Threshold { get; init; }
}