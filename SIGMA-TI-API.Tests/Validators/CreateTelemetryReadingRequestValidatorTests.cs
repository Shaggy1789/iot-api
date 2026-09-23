using Bogus;
using FluentValidation.TestHelper;
using SIGMA_TI_API.Application.DTOs.Telemetry;
using SIGMA_TI_API.Application.Validators;

namespace SIGMA_TI_API.Tests.Validators;

public class CreateTelemetryReadingRequestValidatorTests
{
    private readonly CreateTelemetryReadingRequestValidator _validator;
    private readonly Faker _faker;

    public CreateTelemetryReadingRequestValidatorTests()
    {
        _validator = new CreateTelemetryReadingRequestValidator();
        _faker = new Faker();
    }

    [Fact]
    public void ValidRequest_ShouldBeValid()
    {
        var request = new CreateTelemetryReadingRequest { DeviceId = 1, SensorId = 1, Value = 25.5m };
        var result = _validator.TestValidate(request);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void MissingDeviceId_ShouldHaveValidationError()
    {
        var request = new CreateTelemetryReadingRequest { DeviceId = 0, SensorId = 1, Value = 25.5m };
        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.DeviceId);
    }
}
