using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SIGMA_TI_API.Domain.Entities;

[Table("AuditLogs")]
public class AuditLog
{
    [Key]
    public int Id { get; set; }
    public int UserId { get; set; }
    [Required]
    [MaxLength(100)]
    public string Action { get; set; } = string.Empty;
    [Required]
    [MaxLength(100)]
    public string EntityType { get; set; } = string.Empty;
    public int EntityId { get; set; }
    [MaxLength(2000)]
    public string? Details { get; set; }
    [MaxLength(45)]
    public string? IpAddress { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
