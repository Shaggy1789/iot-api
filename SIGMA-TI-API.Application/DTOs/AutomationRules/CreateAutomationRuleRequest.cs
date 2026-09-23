namespace SIGMA_TI_API.Application.DTOs.AutomationRules;
using System.ComponentModel.DataAnnotations;
public class CreateAutomationRuleRequest
{
    [Required(ErrorMessage = "Name is required")]
    [StringLength(100, ErrorMessage = "Name must not exceed 100 characters")]
    public string Name { get; set; } = string.Empty;
    [StringLength(500)]
    public string? Description { get; set; }
    [Required(ErrorMessage = "ConditionExpression is required")]
    [StringLength(2000)]
    public string ConditionExpression { get; set; } = string.Empty;
    [Required(ErrorMessage = "ActionExpression is required")]
    [StringLength(2000)]
    public string ActionExpression { get; set; } = string.Empty;
}
