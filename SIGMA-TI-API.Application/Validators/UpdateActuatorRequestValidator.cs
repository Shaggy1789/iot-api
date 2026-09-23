using FluentValidation;
using SIGMA_TI_API.Application.DTOs.Actuators;

namespace SIGMA_TI_API.Application.Validators;

public class UpdateActuatorRequestValidator : AbstractValidator<UpdateActuatorRequest>
{
    public UpdateActuatorRequestValidator()
    {
        RuleFor(x => x.Name).MaximumLength(100);
        RuleFor(x => x.ActuatorType).MaximumLength(50);
    }
}
