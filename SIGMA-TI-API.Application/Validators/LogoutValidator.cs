using FluentValidation;
using SIGMA_TI_API.Application.DTOs.Auth;

namespace SIGMA_TI_API.Application.Validators;

public class LogoutValidator : AbstractValidator<LogoutRequest>
{
    public LogoutValidator()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty().WithMessage("Refresh token is required");
    }
}
