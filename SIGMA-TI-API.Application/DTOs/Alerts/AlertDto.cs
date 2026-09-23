namespace SIGMA_TI_API.Application.DTOs.Alerts;
public class AlertDto
{
    public int Id { get; set; }
    public int DeviceId { get; set; }
    public int SensorId { get; set; }
    public string AlertType { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string? Message { get; set; }
    public bool IsResolved { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
