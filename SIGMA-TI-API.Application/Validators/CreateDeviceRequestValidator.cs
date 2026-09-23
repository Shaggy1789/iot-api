using FluentValidation;
using SIGMA_TI_API.Application.DTOs.Devices;

namespace SIGMA_TI_API.Application.Validators;

public class CreateDeviceRequestValidator : AbstractValidator<CreateDeviceRequest>
{
    public CreateDeviceRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.DeviceType).NotEmpty().MaximumLength(50);
        RuleFor(x => x.SerialNumber).NotEmpty().MaximumLength(100);
    }
}
