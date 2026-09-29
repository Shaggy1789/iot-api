using System.Net;
using FluentAssertions;

namespace SIGMA_TI_API.IntegrationTests.Controllers;

public class CorsWebApplicationFactory : CustomWebApplicationFactory
{
    protected override string[] CorsAllowedOrigins => new[] { "http://localhost:5173" };
}

/// <summary>
/// The browser blocks the SSE event stream and any cross-origin call when the API
/// does not answer with the matching CORS headers, so the policy must allow only
/// the configured origins.
/// </summary>
public class CorsTests : IClassFixture<CorsWebApplicationFactory>
{
    private const string AllowedOrigin = "http://localhost:5173";
    private const string ForeignOrigin = "http://evil.example.com";

    private readonly HttpClient _client;

    public CorsTests(CorsWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Preflight_FromAllowedOrigin_ReturnsCorsHeaders()
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/auth/login");
        request.Headers.Add("Origin", AllowedOrigin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type,authorization");

        var response = await _client.SendAsync(request);

        response.Headers.Contains("Access-Control-Allow-Origin").Should().BeTrue();
        response.Headers.GetValues("Access-Control-Allow-Origin").Should().Contain(AllowedOrigin);
    }

    [Fact]
    public async Task Preflight_FromForeignOrigin_DoesNotReceiveCorsHeaders()
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/auth/login");
        request.Headers.Add("Origin", ForeignOrigin);
        request.Headers.Add("Access-Control-Request-Method", "POST");

        var response = await _client.SendAsync(request);

        response.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
    }

    [Fact]
    public async Task SimpleRequest_FromForeignOrigin_DoesNotReceiveCorsHeaders()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/events/stream");
        request.Headers.Add("Origin", ForeignOrigin);

        var response = await _client.SendAsync(request);

        response.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
    }
}
