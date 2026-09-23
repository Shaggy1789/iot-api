using System.Security.Claims;
using Bogus;
using FluentAssertions;
using SIGMA_TI_API.Domain.Entities;
using SIGMA_TI_API.Infrastructure.Configuration;
using SIGMA_TI_API.Infrastructure.Services;
using System.IdentityModel.Tokens.Jwt;

namespace SIGMA_TI_API.Tests.Services;

public class PasswordHasherTests
{
    [Fact]
    public void HashPassword_ShouldReturnDifferentHashes()
    {
        var hasher = new Infrastructure.Services.PasswordHasher();
        var hash1 = hasher.Hash("TestPass123!");
        var hash2 = hasher.Hash("TestPass123!");

        hash1.Should().NotBeEmpty();
        hash2.Should().NotBeEmpty();
        hash1.Should().NotBe(hash2);
    }

    [Fact]
    public void VerifyPassword_ValidPassword_ShouldReturnTrue()
    {
        var hasher = new Infrastructure.Services.PasswordHasher();
        var password = "TestPass123!";
        var hash = hasher.Hash(password);

        var result = hasher.Verify(password, hash);
        result.Should().BeTrue();
    }

    [Fact]
    public void VerifyPassword_InvalidPassword_ShouldReturnFalse()
    {
        var hasher = new Infrastructure.Services.PasswordHasher();
        var password = "TestPass123!";
        var wrongPassword = "WrongPass123!";
        var hash = hasher.Hash(password);

        var result = hasher.Verify(wrongPassword, hash);
        result.Should().BeFalse();
    }

    [Fact]
    public void HashPassword_ShouldNotStorePlainText()
    {
        var hasher = new Infrastructure.Services.PasswordHasher();
        var password = "TestPass123!";
        var hash = hasher.Hash(password);

        hash.Should().NotBe(password);
        hash.Should().NotContain("TestPass123");
    }
}

public class TokenServiceTests
{
    private readonly JwtSettings _jwtSettings;
    private readonly Faker _faker;

    public TokenServiceTests()
    {
        _jwtSettings = new JwtSettings
        {
            SecretKey = "TestSecretKeyThatIsAtLeast64CharactersLongForTestingPurposes!",
            Issuer = "SIGMA-TI-API",
            Audience = "SIGMA-TI-Client",
            AccessTokenExpiryMinutes = 15,
            RefreshTokenExpiryMinutes = 10080
        };
        _faker = new Faker();
    }

    [Fact]
    public async Task GenerateAccessTokenAsync_ValidUser_ShouldReturnToken()
    {
        var tokenService = new TokenService(_jwtSettings);
        var user = new User
        {
            Id = 1,
            Email = _faker.Internet.Email(),
            Username = _faker.Internet.UserName()
        };

        var token = await tokenService.GenerateAccessTokenAsync(user);
        token.Should().NotBeEmpty();
    }

    [Fact]
    public async Task GenerateAccessTokenAsync_TokenShouldBeParseable()
    {
        var tokenService = new TokenService(_jwtSettings);
        var user = new User
        {
            Id = 1,
            Email = _faker.Internet.Email(),
            Username = _faker.Internet.UserName()
        };

        var token = await tokenService.GenerateAccessTokenAsync(user);
        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(token);

        jwt.Claims.Should().Contain(c => c.Type == "sub" && c.Value == "1");
        jwt.Claims.Should().Contain(c => c.Type == "email");
        jwt.Issuer.Should().Be(_jwtSettings.Issuer);
    }

    [Fact]
    public async Task ValidateToken_ValidToken_ShouldReturnNull()
    {
        var tokenService = new TokenService(_jwtSettings);
        var user = new User
        {
            Id = 1,
            Email = _faker.Internet.Email(),
            Username = _faker.Internet.UserName()
        };

        var token = await tokenService.GenerateAccessTokenAsync(user);
        var result = tokenService.ValidateToken(token);
        result.Should().BeNull();
    }

    [Fact]
    public void ValidateToken_InvalidToken_ShouldReturnErrorMessage()
    {
        var tokenService = new TokenService(_jwtSettings);
        var result = tokenService.ValidateToken("invalid.token.value");
        result.Should().NotBeNull();
    }

    [Fact]
    public void GenerateRefreshToken_ShouldReturnNonEmptyString()
    {
        var tokenService = new TokenService(_jwtSettings);
        var token = tokenService.GenerateRefreshToken();
        token.Should().NotBeEmpty();
    }

    [Fact]
    public async Task GetPrincipalFromExpiredToken_ExpiredToken_ShouldReturnPrincipal()
    {
        var tokenService = new TokenService(_jwtSettings);
        var user = new User
        {
            Id = 1,
            Email = _faker.Internet.Email(),
            Username = _faker.Internet.UserName()
        };

        var token = await tokenService.GenerateAccessTokenAsync(user);
        var principal = tokenService.GetPrincipalFromExpiredToken(token);
        principal.Should().NotBeNull();
        principal!.FindFirst(ClaimTypes.NameIdentifier)?.Value.Should().Be("1");
    }
}

public class PasswordHasherIntegrationTests
{
    [Fact]
    public void PasswordHasher_HashAndVerify_ShouldWorkCorrectly()
    {
        var hasher = new Infrastructure.Services.PasswordHasher();
        var password = "SecurePassword123!";

        var hash = hasher.Hash(password);
        hash.Should().NotBeEmpty();
        hash.Should().NotBe(password);

        var isVerified = hasher.Verify(password, hash);
        isVerified.Should().BeTrue();

        var isNotVerified = hasher.Verify("WrongPassword123!", hash);
        isNotVerified.Should().BeFalse();
    }

    [Fact]
    public void PasswordHasher_Hash_ShouldNotBeDeterministic()
    {
        var hasher = new Infrastructure.Services.PasswordHasher();
        var password = "TestPass123!";

        var hash1 = hasher.Hash(password);
        var hash2 = hasher.Hash(password);

        hash1.Should().NotBe(hash2);
    }
}
