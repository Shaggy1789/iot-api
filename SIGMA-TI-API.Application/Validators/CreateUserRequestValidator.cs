using FluentValidation;
using SIGMA_TI_API.Application.DTOs.Users;

namespace SIGMA_TI_API.Application.Validators;

public class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(x => x.Username).NotEmpty().Length(3, 100).Matches(@"^[a-zA-Z0-9_]+$");
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).Matches(@"[a-z]").Matches(@"[A-Z]").Matches(@"[\d]").Matches(@"[!@#$%^&*()_+\-=\[\]{};':""\\|,.<>\/?]");
    }
}
