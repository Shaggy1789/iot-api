using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Bogus;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using SIGMA_TI_API.Application.DTOs.Auth;
using SIGMA_TI_API.Application.DTOs.Common;

namespace SIGMA_TI_API.IntegrationTests.Controllers;

/// <summary>
/// Regression tests for the authorization gap that previously left
/// /api/users management endpoints reachable without any token.
/// </summary>
public class UsersControllerAuthorizationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly Faker _faker = new();

    public UsersControllerAuthorizationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private static string ValidUsername(Faker faker)
    {
        var cleaned = new string(faker.Internet.UserName().Where(c => char.IsLetterOrDigit(c) || c == '_').ToArray());
        return cleaned.Length < 3 ? cleaned.PadRight(3, 'x') : cleaned;
    }

    private async Task<string> RegisterAndGetTokenAsync()
    {
        var request = new RegisterRequest
        {
            Username = ValidUsername(_faker),
            Email = _faker.Internet.Email(),
            Password = "TestPass123!",
            ConfirmPassword = "TestPass123!"
        };

        var response = await _client.PostAsJsonAsync("/api/auth/register", request);
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>();
        return result!.Data!.AccessToken;
    }

    public static TheoryData<string, string, string> ManagementEndpoints => new()
    {
        { "GET", "/api/users", null! },
        { "GET", "/api/users/1", null! },
        { "POST", "/api/users", "{}" },
        { "PUT", "/api/users/1", "{}" },
        { "DELETE", "/api/users/1", null! },
    };

    [Theory]
    [MemberData(nameof(ManagementEndpoints))]
    public async Task ManagementEndpoints_WithoutToken_ShouldReturn401(
        string method, string path, string? body)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (body is not null)
        {
            request.Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
        }

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [MemberData(nameof(ManagementEndpoints))]
    public async Task ManagementEndpoints_WithNonAdminToken_ShouldReturn403(
        string method, string path, string? body)
    {
        var token = await RegisterAndGetTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (body is not null)
        {
            request.Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
        }

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        _client.DefaultRequestHeaders.Authorization = null;
    }

    [Fact]
    public async Task HealthCheck_WithoutToken_ShouldNotRequireAuthorization()
    {
        var response = await _client.GetAsync("/health");

        // The probe endpoint must be reachable anonymously so orchestrators can read it.
        // 503 (not 500) means it resolved its checks and reported MQTT as unhealthy,
        // which is expected: the test suite has no broker.
        response.StatusCode.Should().NotBe(HttpStatusCode.Unauthorized);
        response.StatusCode.Should().NotBe(HttpStatusCode.InternalServerError);
    }
}
