using Bogus;
using FluentValidation.TestHelper;
using SIGMA_TI_API.Application.DTOs.Roles;
using SIGMA_TI_API.Application.Validators;

namespace SIGMA_TI_API.Tests.Validators;

public class CreateRoleRequestValidatorTests
{
    private readonly CreateRoleRequestValidator _validator;

    public CreateRoleRequestValidatorTests() => _validator = new CreateRoleRequestValidator();

    [Fact]
    public void ValidRequest_ShouldBeValid()
    {
        var request = new CreateRoleRequest { Name = "Admin", Description = "Administrator" };
        var result = _validator.TestValidate(request);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void EmptyName_ShouldHaveValidationError()
    {
        var request = new CreateRoleRequest { Name = "" };
        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Name);
    }
}
