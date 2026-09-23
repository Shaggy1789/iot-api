using Bogus;
using FluentValidation.TestHelper;
using SIGMA_TI_API.Application.DTOs.Sensors;
using SIGMA_TI_API.Application.Validators;

namespace SIGMA_TI_API.Tests.Validators;

public class CreateSensorRequestValidatorTests
{
    private readonly CreateSensorRequestValidator _validator;

    public CreateSensorRequestValidatorTests() => _validator = new CreateSensorRequestValidator();

    [Fact]
    public void ValidRequest_ShouldBeValid()
    {
        var request = new CreateSensorRequest { Name = "Test", SensorType = "Temp", DeviceId = 1 };
        var result = _validator.TestValidate(request);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void InvalidDeviceId_ShouldHaveValidationError()
    {
        var request = new CreateSensorRequest { Name = "Test", SensorType = "Temp", DeviceId = -1 };
        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.DeviceId);
    }
}
