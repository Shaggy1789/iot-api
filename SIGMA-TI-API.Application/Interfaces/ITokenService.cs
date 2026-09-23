using System.Security.Claims;
using SIGMA_TI_API.Domain.Entities;
using System.Threading.Tasks;

namespace SIGMA_TI_API.Application.Interfaces;

public interface ITokenService
{
    Task<string> GenerateAccessTokenAsync(Domain.Entities.User user);
    string GenerateRefreshToken();
    int AccessTokenExpiryMinutes { get; }
    int RefreshTokenExpiryMinutes { get; }
    ClaimsPrincipal? GetPrincipalFromExpiredToken(string token);
    string? ValidateToken(string token);
}
