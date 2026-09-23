using Bogus;
using FluentValidation.TestHelper;
using SIGMA_TI_API.Application.DTOs.Devices;
using SIGMA_TI_API.Application.Validators;

namespace SIGMA_TI_API.Tests.Validators;

public class CreateDeviceRequestValidatorTests
{
    private readonly CreateDeviceRequestValidator _validator;

    public CreateDeviceRequestValidatorTests() => _validator = new CreateDeviceRequestValidator();

    [Fact]
    public void ValidRequest_ShouldBeValid()
    {
        var request = new CreateDeviceRequest { Name = "Test", DeviceType = "Sensor", SerialNumber = "SN001" };
        var result = _validator.TestValidate(request);
        result.ShouldNotHaveAnyValidationErrors();
    }
}
