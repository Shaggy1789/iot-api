using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using SIGMA_TI_API.Domain.Enums;

namespace SIGMA_TI_API.Domain.Entities;

[Table("Alerts")]
public class Alert
{
    [Key]
    public int Id { get; set; }
    public int DeviceId { get; set; }
    public int SensorId { get; set; }
    [Required]
    [MaxLength(100)]
    public string AlertType { get; set; } = string.Empty;
    public AlertSeverity Severity { get; set; } = AlertSeverity.Info;
    [MaxLength(1000)]
    public string? Message { get; set; }
    public bool IsResolved { get; set; } = false;
    public DateTime? ResolvedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
