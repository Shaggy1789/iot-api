using Bogus;
using FluentAssertions;
using Moq;
using SIGMA_TI_API.Application.DTOs.Auth;
using SIGMA_TI_API.Application.DTOs.Common;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Services;
using SIGMA_TI_API.Domain.Entities;
using SIGMA_TI_API.Infrastructure.Configuration;
using SIGMA_TI_API.Infrastructure.Services;

namespace SIGMA_TI_API.Tests.Services;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _mockUserRepository;
    private readonly Mock<ITokenService> _mockTokenService;
    private readonly Mock<IRefreshTokenService> _mockRefreshTokenService;
    private readonly Mock<IPasswordHasher> _mockPasswordHasher;
    private readonly JwtSettings _jwtSettings;
    private readonly AuthService _authService;
    private readonly Faker _faker;

    public AuthServiceTests()
    {
        _mockUserRepository = new Mock<IUserRepository>();
        _mockTokenService = new Mock<ITokenService>();
        _mockRefreshTokenService = new Mock<IRefreshTokenService>();
        _mockPasswordHasher = new Mock<IPasswordHasher>();
        _faker = new Faker();

        _jwtSettings = new JwtSettings
        {
            SecretKey = "TestSecretKeyThatIsAtLeast64CharactersLongForTestingPurposes!",
            Issuer = "SIGMA-TI-API",
            Audience = "SIGMA-TI-Client",
            AccessTokenExpiryMinutes = 15,
            RefreshTokenExpiryMinutes = 10080
        };

        _authService = new AuthService(
            _mockUserRepository.Object,
            _mockTokenService.Object,
            _mockRefreshTokenService.Object,
            _mockPasswordHasher.Object);
    }

    #region Register Tests

    [Fact]
    public async Task RegisterAsync_NewUser_ShouldReturnSuccess()
    {
        var request = new RegisterRequest
        {
            Username = _faker.Internet.UserName(),
            Email = _faker.Internet.Email(),
            Password = "TestPass123!",
            ConfirmPassword = "TestPass123!"
        };

        _mockUserRepository.Setup(repo => repo.GetByEmailAsync(request.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        _mockPasswordHasher.Setup(h => h.Hash(request.Password)).Returns("hashed-password");
        _mockTokenService.Setup(t => t.GenerateAccessTokenAsync(It.IsAny<User>())).ReturnsAsync("access-token");
        _mockRefreshTokenService.Setup(r => r.GenerateRefreshTokenAsync(It.IsAny<int>())).ReturnsAsync("refresh-token");
        _mockUserRepository.Setup(repo => repo.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var result = await _authService.RegisterAsync(request, CancellationToken.None);

        result.Success.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.AccessToken.Should().NotBeEmpty();
        result.Data!.RefreshToken.Should().NotBeEmpty();
    }

    [Fact]
    public async Task RegisterAsync_DuplicateEmail_ShouldReturnConflict()
    {
        var request = new RegisterRequest
        {
            Username = _faker.Internet.UserName(),
            Email = "duplicate@example.com",
            Password = "TestPass123!",
            ConfirmPassword = "TestPass123!"
        };

        var existingUser = new User { Email = "duplicate@example.com", IsActive = true };
        _mockUserRepository.Setup(repo => repo.GetByEmailAsync(request.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingUser);

        var result = await _authService.RegisterAsync(request, CancellationToken.None);

        result.Success.Should().BeFalse();
        result.Message.Should().Contain("already exists");
    }

    [Fact]
    public async Task RegisterAsync_ValidUser_ShouldSetActiveAndHashPassword()
    {
        var request = new RegisterRequest
        {
            Username = _faker.Internet.UserName(),
            Email = _faker.Internet.Email(),
            Password = "TestPass123!",
            ConfirmPassword = "TestPass123!"
        };

        _mockUserRepository.Setup(repo => repo.GetByEmailAsync(request.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);
        _mockPasswordHasher.Setup(h => h.Hash(request.Password)).Returns("hashed-password");
        _mockTokenService.Setup(t => t.GenerateAccessTokenAsync(It.IsAny<User>())).ReturnsAsync("access-token");
        _mockRefreshTokenService.Setup(r => r.GenerateRefreshTokenAsync(It.IsAny<int>())).ReturnsAsync("refresh-token");
        _mockUserRepository.Setup(repo => repo.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var result = await _authService.RegisterAsync(request, CancellationToken.None);

        result.Success.Should().BeTrue();
        _mockPasswordHasher.Verify(h => h.Hash(request.Password), Times.Once);
    }

    #endregion

    #region Login Tests

    [Fact]
    public async Task LoginAsync_ValidCredentials_ShouldReturnSuccess()
    {
        var request = new LoginRequest
        {
            Email = "valid@example.com",
            Password = "TestPass123!"
        };

        var user = new User
        {
            Id = 1,
            Email = request.Email,
            Username = "testuser",
            PasswordHash = "hashed-password",
            IsActive = true
        };

        _mockUserRepository.Setup(repo => repo.GetByEmailAsync(request.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockPasswordHasher.Setup(h => h.Verify(request.Password, user.PasswordHash)).Returns(true);
        _mockTokenService.Setup(t => t.GenerateAccessTokenAsync(user)).ReturnsAsync("access-token");
        _mockRefreshTokenService.Setup(r => r.GenerateRefreshTokenAsync(user.Id)).ReturnsAsync("refresh-token");
        _mockUserRepository.Setup(repo => repo.UpdateAsync(user, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var result = await _authService.LoginAsync(request, CancellationToken.None);

        result.Success.Should().BeTrue();
        result.Data.Should().NotBeNull();
    }

    [Fact]
    public async Task LoginAsync_UserNotFound_ShouldReturnUnauthorized()
    {
        var request = new LoginRequest
        {
            Email = "nonexistent@example.com",
            Password = "TestPass123!"
        };

        _mockUserRepository.Setup(repo => repo.GetByEmailAsync(request.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var result = await _authService.LoginAsync(request, CancellationToken.None);

        result.Success.Should().BeFalse();
        result.Message.Should().Contain("Invalid email or password");
    }

    [Fact]
    public async Task LoginAsync_IncorrectPassword_ShouldReturnUnauthorized()
    {
        var request = new LoginRequest
        {
            Email = "valid@example.com",
            Password = "WrongPassword123!"
        };

        var user = new User
        {
            Id = 1,
            Email = request.Email,
            Username = "testuser",
            PasswordHash = "hashed-password",
            IsActive = true
        };

        _mockUserRepository.Setup(repo => repo.GetByEmailAsync(request.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockPasswordHasher.Setup(h => h.Verify(request.Password, user.PasswordHash)).Returns(false);

        var result = await _authService.LoginAsync(request, CancellationToken.None);

        result.Success.Should().BeFalse();
        result.Message.Should().Contain("Invalid email or password");
    }

    [Fact]
    public async Task LoginAsync_UserInactive_ShouldReturnUnauthorized()
    {
        var request = new LoginRequest
        {
            Email = "inactive@example.com",
            Password = "TestPass123!"
        };

        var user = new User
        {
            Id = 1,
            Email = request.Email,
            Username = "testuser",
            PasswordHash = "hashed-password",
            IsActive = false
        };

        _mockUserRepository.Setup(repo => repo.GetByEmailAsync(request.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var result = await _authService.LoginAsync(request, CancellationToken.None);

        result.Success.Should().BeFalse();
        result.Message.Should().Contain("Invalid email or password");
    }

    #endregion

    #region Refresh Token Tests

    [Fact]
    public async Task RefreshTokenAsync_ValidToken_ShouldReturnNewTokens()
    {
        var request = new RefreshTokenRequest
        {
            RefreshToken = "valid-refresh-token"
        };

        _mockRefreshTokenService.Setup(r => r.ValidateRefreshTokenAsync(request.RefreshToken, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RefreshTokenValidationResult { IsValid = true, UserId = 1 });

        var user = new User
        {
            Id = 1,
            Email = "valid@example.com",
            Username = "testuser",
            IsActive = true
        };

        _mockUserRepository.Setup(repo => repo.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockTokenService.Setup(t => t.GenerateAccessTokenAsync(user)).ReturnsAsync("new-access-token");
        _mockRefreshTokenService.Setup(r => r.GenerateRefreshTokenAsync(1)).ReturnsAsync("new-refresh-token");

        var result = await _authService.RefreshTokenAsync(request, CancellationToken.None);

        result.Success.Should().BeTrue();
        result.Data!.AccessToken.Should().NotBeEmpty();
        result.Data!.RefreshToken.Should().NotBeEmpty();
    }

    [Fact]
    public async Task RefreshTokenAsync_InvalidToken_ShouldReturnError()
    {
        var request = new RefreshTokenRequest
        {
            RefreshToken = "invalid-refresh-token"
        };

        _mockRefreshTokenService.Setup(r => r.ValidateRefreshTokenAsync(request.RefreshToken, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RefreshTokenValidationResult { IsValid = false, ErrorMessage = "Invalid refresh token" });

        var result = await _authService.RefreshTokenAsync(request, CancellationToken.None);

        result.Success.Should().BeFalse();
    }

    #endregion

    #region Logout Tests

    [Fact]
    public async Task LogoutAsync_ValidToken_ShouldReturnSuccess()
    {
        var request = new LogoutRequest
        {
            RefreshToken = "valid-refresh-token"
        };

        _mockRefreshTokenService.Setup(r => r.RevokeRefreshTokenAsync(request.RefreshToken, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await _authService.LogoutAsync(request, CancellationToken.None);

        result.Success.Should().BeTrue();
        result.Data.Should().BeTrue();
    }

    [Fact]
    public async Task LogoutAsync_InvalidToken_ShouldReturnError()
    {
        var request = new LogoutRequest
        {
            RefreshToken = "invalid-refresh-token"
        };

        _mockRefreshTokenService.Setup(r => r.RevokeRefreshTokenAsync(request.RefreshToken, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await _authService.LogoutAsync(request, CancellationToken.None);

        result.Success.Should().BeFalse();
    }

    #endregion

    #region GetMe Tests

    [Fact]
    public async Task GetMeAsync_ValidUser_ShouldReturnUser()
    {
        var user = new User
        {
            Id = 1,
            Email = "valid@example.com",
            Username = "testuser",
            IsActive = true
        };

        _mockUserRepository.Setup(repo => repo.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var result = await _authService.GetMeAsync(1, CancellationToken.None);

        result.Success.Should().BeTrue();
        result.Data!.Email.Should().Be("valid@example.com");
        result.Data!.Username.Should().Be("testuser");
    }

    [Fact]
    public async Task GetMeAsync_UserNotFound_ShouldReturnError()
    {
        _mockUserRepository.Setup(repo => repo.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var result = await _authService.GetMeAsync(999, CancellationToken.None);

        result.Success.Should().BeFalse();
        result.Message.Should().Contain("not found");
    }

    #endregion
}
