using SIGMA_TI_API.Application.DTOs.Auth;
using SIGMA_TI_API.Application.DTOs.Common;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Domain.Entities;

namespace SIGMA_TI_API.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly ITokenService _tokenService;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly IPasswordHasher _passwordHasher;

    public AuthService(
        IUserRepository userRepository,
        ITokenService tokenService,
        IRefreshTokenService refreshTokenService,
        IPasswordHasher passwordHasher)
    {
        _userRepository = userRepository;
        _tokenService = tokenService;
        _refreshTokenService = refreshTokenService;
        _passwordHasher = passwordHasher;
    }

    public async Task<ApiResponse<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var existingUser = await _userRepository.GetByEmailAsync(request.Email, cancellationToken);
        if (existingUser != null)
        {
            return ApiResponse<AuthResponse>.ErrorResponse("A user with this email already exists", new Dictionary<string, string[]>
            {
                ["Email"] = new[] { "Email already registered" }
            });
        }

        var user = new Domain.Entities.User
        {
            Username = request.Username,
            Email = request.Email,
            PasswordHash = _passwordHasher.Hash(request.Password),
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _userRepository.AddAsync(user, cancellationToken);

        var userDto = MapToUserDto(user);
        var tokens = await GenerateTokens(user);

        return ApiResponse<AuthResponse>.SuccessResponse(new AuthResponse
        {
            AccessToken = tokens.AccessToken,
            RefreshToken = tokens.RefreshToken,
            ExpiresAt = tokens.ExpiresAt,
            User = userDto
        });
    }

    public async Task<ApiResponse<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email, cancellationToken);
        if (user == null || !user.IsActive)
        {
            return ApiResponse<AuthResponse>.ErrorResponse("Invalid email or password", new Dictionary<string, string[]>
            {
                ["Email"] = new[] { "Invalid credentials" }
            });
        }

        if (!_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            return ApiResponse<AuthResponse>.ErrorResponse("Invalid email or password", new Dictionary<string, string[]>
            {
                ["Password"] = new[] { "Invalid credentials" }
            });
        }

        user.UpdatedAt = DateTime.UtcNow;
        await _userRepository.UpdateAsync(user, cancellationToken);

        var userDto = MapToUserDto(user);
        var tokens = await GenerateTokens(user);

        return ApiResponse<AuthResponse>.SuccessResponse(new AuthResponse
        {
            AccessToken = tokens.AccessToken,
            RefreshToken = tokens.RefreshToken,
            ExpiresAt = tokens.ExpiresAt,
            User = userDto
        });
    }

    public async Task<ApiResponse<TokenResponse>> RefreshTokenAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default)
    {
        var validatedToken = await _refreshTokenService.ValidateRefreshTokenAsync(request.RefreshToken, cancellationToken);
        if (!validatedToken.IsValid)
        {
            return ApiResponse<TokenResponse>.ErrorResponse(validatedToken.ErrorMessage ?? "Invalid refresh token");
        }

        var userId = validatedToken.UserId ?? 0;
        if (userId == 0)
        {
            return ApiResponse<TokenResponse>.ErrorResponse("Invalid refresh token");
        }
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user == null || !user.IsActive)
        {
            return ApiResponse<TokenResponse>.ErrorResponse("User not found or inactive");
        }

        var tokens = await GenerateTokens(user);

        return ApiResponse<TokenResponse>.SuccessResponse(new TokenResponse
        {
            AccessToken = tokens.AccessToken,
            RefreshToken = tokens.RefreshToken,
            ExpiresAt = tokens.ExpiresAt
        });
    }

    public async Task<ApiResponse<bool>> LogoutAsync(LogoutRequest request, CancellationToken cancellationToken = default)
    {
        var revoked = await _refreshTokenService.RevokeRefreshTokenAsync(request.RefreshToken, cancellationToken);
        if (!revoked)
        {
            return ApiResponse<bool>.ErrorResponse("Invalid or already revoked refresh token");
        }

        return ApiResponse<bool>.SuccessResponse(true, "Logged out successfully");
    }

    public async Task<ApiResponse<UserDto>> GetMeAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user == null)
        {
            return ApiResponse<UserDto>.ErrorResponse("User not found");
        }

        return ApiResponse<UserDto>.SuccessResponse(MapToUserDto(user));
    }

    private async Task<TokenResponse> GenerateTokens(Domain.Entities.User user)
    {
        var accessToken = await _tokenService.GenerateAccessTokenAsync(user);
        var refreshToken = await _refreshTokenService.GenerateRefreshTokenAsync(user.Id);
        return new TokenResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = DateTime.UtcNow.AddMinutes(_tokenService.AccessTokenExpiryMinutes)
        };
    }

    private UserDto MapToUserDto(Domain.Entities.User user)
    {
        return new UserDto
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt
        };
    }
}
