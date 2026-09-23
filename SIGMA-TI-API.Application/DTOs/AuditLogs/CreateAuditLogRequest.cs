namespace SIGMA_TI_API.Application.DTOs.AuditLogs;
using System.ComponentModel.DataAnnotations;
public class CreateAuditLogRequest
{
    [Required]
    public int UserId { get; set; }
    [Required]
    [StringLength(100)]
    public string Action { get; set; } = string.Empty;
    [Required]
    [StringLength(100)]
    public string EntityType { get; set; } = string.Empty;
    public int EntityId { get; set; }
    [StringLength(2000)]
    public string? Details { get; set; }
    [StringLength(45)]
    public string? IpAddress { get; set; }
}
