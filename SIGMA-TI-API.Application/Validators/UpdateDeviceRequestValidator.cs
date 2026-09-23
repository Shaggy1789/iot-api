using FluentValidation;
using SIGMA_TI_API.Application.DTOs.Devices;

namespace SIGMA_TI_API.Application.Validators;

public class UpdateDeviceRequestValidator : AbstractValidator<UpdateDeviceRequest>
{
    public UpdateDeviceRequestValidator()
    {
        RuleFor(x => x.Name).MaximumLength(100);
        RuleFor(x => x.DeviceType).MaximumLength(50);
        RuleFor(x => x.Location).MaximumLength(200);
    }
}
