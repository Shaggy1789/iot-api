using System.Net;
using System.Net.Http.Json;
using Bogus;
using FluentAssertions;
using SIGMA_TI_API.Application.DTOs.Auth;

namespace SIGMA_TI_API.IntegrationTests.Controllers;

/// <summary>
/// Verifies the auth endpoints are actually throttled, which is the control that
/// limits credential-guessing / brute-force against /api/auth/login and /register.
/// </summary>
public class RateLimitedWebApplicationFactory : CustomWebApplicationFactory
{
    protected override int AuthPermitLimit => 3;
}

public class RateLimitingTests : IClassFixture<RateLimitedWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly Faker _faker = new();

    public RateLimitingTests(RateLimitedWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private static object LoginBody(string email) => new
    {
        Email = email,
        Password = "TestPass123!"
    };

    [Fact]
    public async Task Login_ExceedingPermitLimit_ShouldReturn429()
    {
        var statuses = new List<HttpStatusCode>();

        // The factory allows 3 login attempts per window; the 4th must be rejected.
        for (var i = 0; i < 5; i++)
        {
            var response = await _client.PostAsJsonAsync("/api/auth/login", LoginBody($"nobody{i}@example.com"));
            statuses.Add(response.StatusCode);
        }

        statuses.Take(3).Should().OnlyContain(s => s == HttpStatusCode.Unauthorized,
            "the first requests in the window are within the permit limit");

        statuses.Skip(3).Should().OnlyContain(s => s == HttpStatusCode.TooManyRequests,
            "requests beyond the permit limit must be throttled");
    }

    [Fact]
    public async Task ThrottledRequest_ReturnsRetryAfterHeader()
    {
        for (var i = 0; i < 4; i++)
        {
            await _client.PostAsJsonAsync("/api/auth/login", LoginBody($"retry{i}@example.com"));
        }

        var response = await _client.PostAsJsonAsync("/api/auth/login", LoginBody("retry-final@example.com"));

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        response.Headers.Should().ContainKey("Retry-After");
    }

    [Fact]
    public async Task Register_IsAlsoRateLimited()
    {
        HttpStatusCode? lastStatus = null;

        for (var i = 0; i < 4; i++)
        {
            var request = new RegisterRequest
            {
                Username = $"rateuser{i}",
                Email = $"rateuser{i}@example.com",
                Password = "TestPass123!",
                ConfirmPassword = "TestPass123!"
            };
            var response = await _client.PostAsJsonAsync("/api/auth/register", request);
            lastStatus = response.StatusCode;
        }

        lastStatus.Should().Be(HttpStatusCode.TooManyRequests);
    }
}
