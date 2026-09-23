using FluentValidation;
using SIGMA_TI_API.Application.DTOs.Roles;

namespace SIGMA_TI_API.Application.Validators;

public class CreateRoleRequestValidator : AbstractValidator<CreateRoleRequest>
{
    public CreateRoleRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
    }
}
