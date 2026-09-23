using SIGMA_TI_API.Domain.Entities;

namespace SIGMA_TI_API.Application.Interfaces;

public interface IRefreshTokenService
{
    Task<string> GenerateRefreshTokenAsync(int userId);
    Task<RefreshTokenValidationResult> ValidateRefreshTokenAsync(string token, CancellationToken cancellationToken = default);
    Task<bool> RevokeRefreshTokenAsync(string token, CancellationToken cancellationToken = default);
    Task RevokeAllRefreshTokensAsync(int userId, CancellationToken cancellationToken = default);
}

public class RefreshTokenValidationResult
{
    public bool IsValid { get; set; }
    public int? UserId { get; set; }
    public string? ErrorMessage { get; set; }
}
