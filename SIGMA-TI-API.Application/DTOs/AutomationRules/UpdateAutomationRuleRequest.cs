namespace SIGMA_TI_API.Application.DTOs.AutomationRules;
using System.ComponentModel.DataAnnotations;
public class UpdateAutomationRuleRequest
{
    [StringLength(100)]
    public string? Name { get; set; }
    [StringLength(500)]
    public string? Description { get; set; }
    [StringLength(2000)]
    public string? ConditionExpression { get; set; }
    [StringLength(2000)]
    public string? ActionExpression { get; set; }
}
