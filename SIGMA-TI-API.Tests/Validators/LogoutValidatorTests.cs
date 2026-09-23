using Bogus;
using FluentValidation.TestHelper;
using SIGMA_TI_API.Application.DTOs.Auth;
using SIGMA_TI_API.Application.Validators;

namespace SIGMA_TI_API.Tests.Validators;

public class LogoutValidatorTests
{
    private readonly LogoutValidator _validator;

    public LogoutValidatorTests()
    {
        _validator = new LogoutValidator();
    }

    [Fact]
    public void LogoutValidator_ValidRequest_ShouldBeValid()
    {
        var request = new LogoutRequest
        {
            RefreshToken = "valid-refresh-token-123"
        };

        var result = _validator.TestValidate(request);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void LogoutValidator_EmptyToken_ShouldHaveValidationError()
    {
        var request = new LogoutRequest
        {
            RefreshToken = ""
        };

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.RefreshToken);
    }
}
