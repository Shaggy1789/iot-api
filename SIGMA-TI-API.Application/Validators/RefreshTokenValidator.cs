using FluentValidation;
using SIGMA_TI_API.Application.DTOs.Auth;

namespace SIGMA_TI_API.Application.Validators;

public class RefreshTokenValidator : AbstractValidator<RefreshTokenRequest>
{
    public RefreshTokenValidator()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty().WithMessage("Refresh token is required")
            .MinimumLength(1).WithMessage("Refresh token is required");
    }
}
