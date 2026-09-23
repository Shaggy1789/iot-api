namespace SIGMA_TI_API.Application.DTOs.AutomationRules;
public class AutomationRuleDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string ConditionExpression { get; set; } = string.Empty;
    public string ActionExpression { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
