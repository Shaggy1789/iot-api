using FluentValidation;
using SIGMA_TI_API.Application.DTOs.Alerts;

namespace SIGMA_TI_API.Application.Validators;

public class CreateAlertRequestValidator : AbstractValidator<CreateAlertRequest>
{
    public CreateAlertRequestValidator()
    {
        RuleFor(x => x.DeviceId).NotEmpty();
        RuleFor(x => x.SensorId).NotEmpty();
        RuleFor(x => x.AlertType).NotEmpty().MaximumLength(100);
    }
}
