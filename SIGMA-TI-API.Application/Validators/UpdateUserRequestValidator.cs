using FluentValidation;
using SIGMA_TI_API.Application.DTOs.Users;

namespace SIGMA_TI_API.Application.Validators;

public class UpdateUserRequestValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserRequestValidator()
    {
        RuleFor(x => x.Username).MaximumLength(100).Matches(@"^[a-zA-Z0-9_]+$");
        RuleFor(x => x.Email).EmailAddress();
    }
}
