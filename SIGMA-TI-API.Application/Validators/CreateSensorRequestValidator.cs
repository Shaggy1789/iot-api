using FluentValidation;
using SIGMA_TI_API.Application.DTOs.Sensors;

namespace SIGMA_TI_API.Application.Validators;

public class CreateSensorRequestValidator : AbstractValidator<CreateSensorRequest>
{
    public CreateSensorRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.SensorType).NotEmpty().MaximumLength(50);
        RuleFor(x => x.DeviceId).GreaterThan(0);
    }
}
