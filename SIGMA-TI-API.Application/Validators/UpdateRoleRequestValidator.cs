using FluentValidation;
using SIGMA_TI_API.Application.DTOs.Roles;

namespace SIGMA_TI_API.Application.Validators;

public class UpdateRoleRequestValidator : AbstractValidator<UpdateRoleRequest>
{
    public UpdateRoleRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
    }
}
