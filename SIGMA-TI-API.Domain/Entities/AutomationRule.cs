using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SIGMA_TI_API.Domain.Entities;

[Table("AutomationRules")]
public class AutomationRule
{
    [Key]
    public int Id { get; set; }
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;
    [MaxLength(500)]
    public string? Description { get; set; }
    [Required]
    [MaxLength(2000)]
    public string ConditionExpression { get; set; } = string.Empty;
    [Required]
    [MaxLength(2000)]
    public string ActionExpression { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
