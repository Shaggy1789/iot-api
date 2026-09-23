using Bogus;
using FluentValidation.TestHelper;
using SIGMA_TI_API.Application.DTOs.Users;
using SIGMA_TI_API.Application.Validators;

namespace SIGMA_TI_API.Tests.Validators;

public class CreateUserRequestValidatorTests
{
    private readonly CreateUserRequestValidator _validator;
    private readonly Faker _faker;

    public CreateUserRequestValidatorTests()
    {
        _validator = new CreateUserRequestValidator();
        _faker = new Faker();
    }

    [Fact]
    public void ValidRequest_ShouldBeValid()
    {
        var username = _faker.Internet.UserName().Replace(".", "_");
        if (username.Length < 3) username = "user_" + username;
        var request = new CreateUserRequest { Username = username, Email = _faker.Internet.Email(), Password = "TestPass123!" };
        var result = _validator.TestValidate(request);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void ShortPassword_ShouldHaveValidationError()
    {
        var request = new CreateUserRequest { Username = _faker.Internet.UserName(), Email = _faker.Internet.Email(), Password = "Short1!" };
        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }
}
