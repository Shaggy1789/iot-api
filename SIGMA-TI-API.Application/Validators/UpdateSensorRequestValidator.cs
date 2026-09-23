using FluentValidation;
using SIGMA_TI_API.Application.DTOs.Sensors;

namespace SIGMA_TI_API.Application.Validators;

public class UpdateSensorRequestValidator : AbstractValidator<UpdateSensorRequest>
{
    public UpdateSensorRequestValidator()
    {
        RuleFor(x => x.Name).MaximumLength(100);
        RuleFor(x => x.SensorType).MaximumLength(50);
        RuleFor(x => x.Unit).MaximumLength(20);
    }
}
