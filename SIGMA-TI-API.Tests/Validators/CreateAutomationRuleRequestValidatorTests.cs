using Bogus;
using FluentValidation.TestHelper;
using SIGMA_TI_API.Application.DTOs.AutomationRules;
using SIGMA_TI_API.Application.Validators;

namespace SIGMA_TI_API.Tests.Validators;

public class CreateAutomationRuleRequestValidatorTests
{
    private readonly CreateAutomationRuleRequestValidator _validator;

    public CreateAutomationRuleRequestValidatorTests() => _validator = new CreateAutomationRuleRequestValidator();

    [Fact]
    public void ValidRequest_ShouldBeValid()
    {
        var request = new CreateAutomationRuleRequest { Name = "Test", ConditionExpression = "x > 10", ActionExpression = "y = 20" };
        var result = _validator.TestValidate(request);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void MissingName_ShouldHaveValidationError()
    {
        var request = new CreateAutomationRuleRequest { Name = "", ConditionExpression = "x > 10", ActionExpression = "y = 20" };
        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Name);
    }
}
