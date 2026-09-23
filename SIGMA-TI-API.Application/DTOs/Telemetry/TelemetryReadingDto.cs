namespace SIGMA_TI_API.Application.DTOs.Telemetry;
public class TelemetryReadingDto
{
    public int Id { get; set; }
    public int DeviceId { get; set; }
    public int SensorId { get; set; }
    public decimal Value { get; set; }
    public string? Unit { get; set; }
    public DateTime Timestamp { get; set; }
    public DateTime CreatedAt { get; set; }
}
