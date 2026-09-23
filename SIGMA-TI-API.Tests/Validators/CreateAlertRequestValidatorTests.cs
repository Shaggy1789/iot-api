using Bogus;
using FluentValidation.TestHelper;
using SIGMA_TI_API.Application.DTOs.Alerts;
using SIGMA_TI_API.Application.Validators;

namespace SIGMA_TI_API.Tests.Validators;

public class CreateAlertRequestValidatorTests
{
    private readonly CreateAlertRequestValidator _validator;

    public CreateAlertRequestValidatorTests() => _validator = new CreateAlertRequestValidator();

    [Fact]
    public void ValidRequest_ShouldBeValid()
    {
        var request = new CreateAlertRequest { DeviceId = 1, SensorId = 1, AlertType = "Test" };
        var result = _validator.TestValidate(request);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void MissingAlertType_ShouldHaveValidationError()
    {
        var request = new CreateAlertRequest { DeviceId = 1, SensorId = 1, AlertType = "" };
        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.AlertType);
    }
}
