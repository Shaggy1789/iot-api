using Bogus;
using FluentValidation.TestHelper;
using SIGMA_TI_API.Application.DTOs.Auth;
using SIGMA_TI_API.Application.Validators;

namespace SIGMA_TI_API.Tests.Validators;

public class RefreshTokenValidatorTests
{
    private readonly RefreshTokenValidator _validator;

    public RefreshTokenValidatorTests()
    {
        _validator = new RefreshTokenValidator();
    }

    [Fact]
    public void RefreshTokenValidator_ValidRequest_ShouldBeValid()
    {
        var request = new RefreshTokenRequest
        {
            RefreshToken = "valid-refresh-token-123"
        };

        var result = _validator.TestValidate(request);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void RefreshTokenValidator_EmptyToken_ShouldHaveValidationError()
    {
        var request = new RefreshTokenRequest
        {
            RefreshToken = ""
        };

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.RefreshToken);
    }

    [Fact]
    public void RefreshTokenValidator_NullToken_ShouldHaveValidationError()
    {
        var request = new RefreshTokenRequest
        {
            RefreshToken = null!
        };

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.RefreshToken);
    }
}
