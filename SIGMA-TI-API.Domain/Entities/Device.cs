using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SIGMA_TI_API.Domain.Entities;

[Table("Devices")]
public class Device
{
    [Key]
    public int Id { get; set; }
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;
    [Required]
    [MaxLength(50)]
    public string DeviceType { get; set; } = string.Empty;
    [Required]
    [MaxLength(100)]
    public string SerialNumber { get; set; } = string.Empty;
    [MaxLength(200)]
    public string? Location { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastSeen { get; set; }
    [MaxLength(50)]
    public string? FirmwareVersion { get; set; }
    public long? Uptime { get; set; }
    [MaxLength(45)]
    public string? IpAddress { get; set; }
}
