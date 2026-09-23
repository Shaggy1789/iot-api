using FluentValidation;
using SIGMA_TI_API.Application.DTOs.Actuators;

namespace SIGMA_TI_API.Application.Validators;

public class CreateActuatorRequestValidator : AbstractValidator<CreateActuatorRequest>
{
    public CreateActuatorRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ActuatorType).NotEmpty().MaximumLength(50);
        RuleFor(x => x.DeviceId).GreaterThan(0);
    }
}
