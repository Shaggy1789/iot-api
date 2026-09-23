using FluentValidation;
using SIGMA_TI_API.Application.DTOs.AutomationRules;

namespace SIGMA_TI_API.Application.Validators;

public class CreateAutomationRuleRequestValidator : AbstractValidator<CreateAutomationRuleRequest>
{
    public CreateAutomationRuleRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ConditionExpression).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.ActionExpression).NotEmpty().MaximumLength(2000);
    }
}
