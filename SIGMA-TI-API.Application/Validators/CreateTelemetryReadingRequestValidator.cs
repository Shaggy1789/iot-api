using FluentValidation;
using SIGMA_TI_API.Application.DTOs.Telemetry;

namespace SIGMA_TI_API.Application.Validators;

public class CreateTelemetryReadingRequestValidator : AbstractValidator<CreateTelemetryReadingRequest>
{
    public CreateTelemetryReadingRequestValidator()
    {
        RuleFor(x => x.DeviceId).NotEmpty();
        RuleFor(x => x.SensorId).NotEmpty();
        RuleFor(x => x.Value).NotEmpty();
    }
}
