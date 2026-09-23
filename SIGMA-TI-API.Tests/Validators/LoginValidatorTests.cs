using Bogus;
using FluentValidation.TestHelper;
using SIGMA_TI_API.Application.DTOs.Auth;
using SIGMA_TI_API.Application.Validators;

namespace SIGMA_TI_API.Tests.Validators;

public class LoginValidatorTests
{
    private readonly LoginValidator _validator;
    private readonly Faker _faker;

    public LoginValidatorTests()
    {
        _validator = new LoginValidator();
        _faker = new Faker();
    }

    [Fact]
    public void LoginValidator_ValidRequest_ShouldBeValid()
    {
        var request = new LoginRequest
        {
            Email = _faker.Internet.Email(),
            Password = "AnyPassword123!"
        };

        var result = _validator.TestValidate(request);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void LoginValidator_MissingEmail_ShouldHaveValidationError()
    {
        var request = new LoginRequest
        {
            Email = "",
            Password = "AnyPassword123!"
        };

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void LoginValidator_InvalidEmail_ShouldHaveValidationError()
    {
        var request = new LoginRequest
        {
            Email = "not-an-email",
            Password = "AnyPassword123!"
        };

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void LoginValidator_MissingPassword_ShouldHaveValidationError()
    {
        var request = new LoginRequest
        {
            Email = _faker.Internet.Email(),
            Password = ""
        };

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }
}
