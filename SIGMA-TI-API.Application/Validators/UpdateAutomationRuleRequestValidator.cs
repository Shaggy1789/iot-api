using FluentValidation;
using SIGMA_TI_API.Application.DTOs.AutomationRules;

namespace SIGMA_TI_API.Application.Validators;

public class UpdateAutomationRuleRequestValidator : AbstractValidator<UpdateAutomationRuleRequest>
{
    public UpdateAutomationRuleRequestValidator()
    {
        RuleFor(x => x.Name).MaximumLength(100);
        RuleFor(x => x.ConditionExpression).MaximumLength(2000);
        RuleFor(x => x.ActionExpression).MaximumLength(2000);
    }
}
