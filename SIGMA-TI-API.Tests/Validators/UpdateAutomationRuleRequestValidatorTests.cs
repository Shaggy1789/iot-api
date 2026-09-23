using Bogus;
using FluentValidation.TestHelper;
using SIGMA_TI_API.Application.DTOs.AutomationRules;
using SIGMA_TI_API.Application.Validators;

namespace SIGMA_TI_API.Tests.Validators;

public class UpdateAutomationRuleRequestValidatorTests
{
    private readonly UpdateAutomationRuleRequestValidator _validator;

    public UpdateAutomationRuleRequestValidatorTests() => _validator = new UpdateAutomationRuleRequestValidator();

    [Fact]
    public void ValidRequest_ShouldBeValid()
    {
        var request = new UpdateAutomationRuleRequest { Name = "Updated" };
        var result = _validator.TestValidate(request);
        result.ShouldNotHaveAnyValidationErrors();
    }
}
