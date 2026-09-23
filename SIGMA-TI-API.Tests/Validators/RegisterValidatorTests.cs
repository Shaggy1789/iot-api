using Bogus;
using FluentValidation.TestHelper;
using SIGMA_TI_API.Application.DTOs.Auth;
using SIGMA_TI_API.Application.Validators;

namespace SIGMA_TI_API.Tests.Validators;

public class RegisterValidatorTests
{
    private readonly RegisterValidator _validator;
    private readonly Faker _faker;

    public RegisterValidatorTests()
    {
        _validator = new RegisterValidator();
        _faker = new Faker();
    }

    [Fact]
    public void RegisterValidator_ValidRequest_ShouldBeValid()
    {
        var request = new RegisterRequest
        {
            Username = _faker.Internet.UserName().Replace(".", "_"),
            Email = _faker.Internet.Email(),
            Password = "TestPass123!",
            ConfirmPassword = "TestPass123!"
        };

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void RegisterValidator_MissingUsername_ShouldHaveValidationError()
    {
        var request = new RegisterRequest
        {
            Username = "",
            Email = _faker.Internet.Email(),
            Password = "TestPass123!",
            ConfirmPassword = "TestPass123!"
        };

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Username);
    }

    [Fact]
    public void RegisterValidator_UsernameTooShort_ShouldHaveValidationError()
    {
        var request = new RegisterRequest
        {
            Username = "ab",
            Email = _faker.Internet.Email(),
            Password = "TestPass123!",
            ConfirmPassword = "TestPass123!"
        };

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Username);
    }

    [Fact]
    public void RegisterValidator_InvalidEmail_ShouldHaveValidationError()
    {
        var request = new RegisterRequest
        {
            Username = _faker.Internet.UserName().Replace(".", "_"),
            Email = "invalid-email",
            Password = "TestPass123!",
            ConfirmPassword = "TestPass123!"
        };

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void RegisterValidator_MissingEmail_ShouldHaveValidationError()
    {
        var request = new RegisterRequest
        {
            Username = _faker.Internet.UserName().Replace(".", "_"),
            Email = "",
            Password = "TestPass123!",
            ConfirmPassword = "TestPass123!"
        };

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void RegisterValidator_ShortPassword_ShouldHaveValidationError()
    {
        var request = new RegisterRequest
        {
            Username = _faker.Internet.UserName().Replace(".", "_"),
            Email = _faker.Internet.Email(),
            Password = "Short1!",
            ConfirmPassword = "Short1!"
        };

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public void RegisterValidator_PasswordNoUppercase_ShouldHaveValidationError()
    {
        var request = new RegisterRequest
        {
            Username = _faker.Internet.UserName().Replace(".", "_"),
            Email = _faker.Internet.Email(),
            Password = "lowercase123!",
            ConfirmPassword = "lowercase123!"
        };

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public void RegisterValidator_PasswordNoLowercase_ShouldHaveValidationError()
    {
        var request = new RegisterRequest
        {
            Username = _faker.Internet.UserName().Replace(".", "_"),
            Email = _faker.Internet.Email(),
            Password = "UPPERCASE123!",
            ConfirmPassword = "UPPERCASE123!"
        };

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public void RegisterValidator_PasswordNoNumber_ShouldHaveValidationError()
    {
        var request = new RegisterRequest
        {
            Username = _faker.Internet.UserName().Replace(".", "_"),
            Email = _faker.Internet.Email(),
            Password = "NoNumber!",
            ConfirmPassword = "NoNumber!"
        };

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public void RegisterValidator_PasswordNoSpecialChar_ShouldHaveValidationError()
    {
        var request = new RegisterRequest
        {
            Username = _faker.Internet.UserName().Replace(".", "_"),
            Email = _faker.Internet.Email(),
            Password = "NoSpecial123",
            ConfirmPassword = "NoSpecial123"
        };

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public void RegisterValidator_PasswordsDoNotMatch_ShouldHaveValidationError()
    {
        var request = new RegisterRequest
        {
            Username = _faker.Internet.UserName().Replace(".", "_"),
            Email = _faker.Internet.Email(),
            Password = "TestPass123!",
            ConfirmPassword = "DifferentPass123!"
        };

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.ConfirmPassword);
    }

    [Fact]
    public void RegisterValidator_MissingConfirmPassword_ShouldHaveValidationError()
    {
        var request = new RegisterRequest
        {
            Username = _faker.Internet.UserName().Replace(".", "_"),
            Email = _faker.Internet.Email(),
            Password = "TestPass123!",
            ConfirmPassword = ""
        };

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.ConfirmPassword);
    }

    [Fact]
    public void RegisterValidator_UsernameWithSpecialChars_ShouldHaveValidationError()
    {
        var request = new RegisterRequest
        {
            Username = "user@name!",
            Email = _faker.Internet.Email(),
            Password = "TestPass123!",
            ConfirmPassword = "TestPass123!"
        };

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Username);
    }

    [Fact]
    public void RegisterValidator_EmailTooLong_ShouldHaveValidationError()
    {
        var request = new RegisterRequest
        {
            Username = _faker.Internet.UserName().Replace(".", "_"),
            Email = new string('a', 300),
            Password = "TestPass123!",
            ConfirmPassword = "TestPass123!"
        };

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Email);
    }
}
