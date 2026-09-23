using System.Linq;
using Microsoft.EntityFrameworkCore;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Domain.Entities;
using SIGMA_TI_API.Infrastructure.Configuration;
using SIGMA_TI_API.Infrastructure.Data;

namespace SIGMA_TI_API.Infrastructure.Services;

public class RefreshTokenService : IRefreshTokenService
{
    private readonly SigmaTiDbContext _dbContext;
    private readonly JwtSettings _jwtSettings;

    public RefreshTokenService(
        SigmaTiDbContext dbContext,
        JwtSettings jwtSettings)
    {
        _dbContext = dbContext;
        _jwtSettings = jwtSettings;
    }

    public async Task<string> GenerateRefreshTokenAsync(int userId)
    {
        var token = Guid.NewGuid().ToString() + Guid.NewGuid().ToString();
        var expiry = DateTime.UtcNow.AddMinutes(_jwtSettings.RefreshTokenExpiryMinutes);

        var user = await _dbContext.Users.FindAsync(new object[] { userId }, CancellationToken.None);
        if (user != null)
        {
            user.RefreshToken = token;
            user.RefreshTokenExpiry = expiry;
            await _dbContext.SaveChangesAsync(CancellationToken.None);
        }

        return token;
    }

    public async Task<RefreshTokenValidationResult> ValidateRefreshTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.RefreshToken == token, cancellationToken);

        if (user != null && user.IsActive && user.RefreshTokenExpiry > DateTime.UtcNow)
        {
            return new RefreshTokenValidationResult { IsValid = true, UserId = user.Id };
        }

        return new RefreshTokenValidationResult { IsValid = false, ErrorMessage = "Invalid or expired refresh token" };
    }

    public async Task<bool> RevokeRefreshTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.RefreshToken == token, cancellationToken);
        if (user == null)
        {
            return false;
        }

        user.RefreshToken = string.Empty;
        user.RefreshTokenExpiry = null;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task RevokeAllRefreshTokensAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users.FindAsync(new object[] { userId }, cancellationToken);
        if (user != null)
        {
            user.RefreshToken = string.Empty;
            user.RefreshTokenExpiry = null;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
