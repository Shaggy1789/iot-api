using Bogus;
using FluentValidation.TestHelper;
using SIGMA_TI_API.Application.DTOs.Actuators;
using SIGMA_TI_API.Application.Validators;

namespace SIGMA_TI_API.Tests.Validators;

public class CreateActuatorRequestValidatorTests
{
    private readonly CreateActuatorRequestValidator _validator;

    public CreateActuatorRequestValidatorTests() => _validator = new CreateActuatorRequestValidator();

    [Fact]
    public void ValidRequest_ShouldBeValid()
    {
        var request = new CreateActuatorRequest { Name = "Test", ActuatorType = "Motor", DeviceId = 1 };
        var result = _validator.TestValidate(request);
        result.ShouldNotHaveAnyValidationErrors();
    }
}
