using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SIGMA_TI_API.Domain.Entities;

[Table("TelemetryReadings")]
public class TelemetryReading
{
    [Key]
    public int Id { get; set; }
    public int DeviceId { get; set; }
    public int SensorId { get; set; }
    [Required]
    [Column(TypeName = "decimal(18,4)")]
    public decimal Value { get; set; }
    [MaxLength(20)]
    public string? Unit { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
