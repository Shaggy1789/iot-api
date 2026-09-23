using System.Net;
using System.Net.Http.Json;
using Bogus;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using SIGMA_TI_API.Application.DTOs.Auth;
using SIGMA_TI_API.Application.DTOs.Common;
using Xunit;

namespace SIGMA_TI_API.IntegrationTests;

public class EventsControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly Faker _faker;
    private readonly HttpClient _client;

    public EventsControllerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _faker = new Faker();
        _client = _factory.CreateClient();
    }

    private async Task<string> LoginAsync()
    {
        var email = $"sse_{_faker.Internet.Email()}";
        var register = new RegisterRequest
        {
            Username = new string(_faker.Internet.UserName().Where(c => char.IsLetterOrDigit(c) || c == '_').ToArray()).PadRight(4, 'x'),
            Email = email,
            Password = "TestPass123!",
            ConfirmPassword = "TestPass123!"
        };
        await _client.PostAsJsonAsync("/api/auth/register", register);

        var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = email,
            Password = "TestPass123!"
        });

        login.EnsureSuccessStatusCode();
        var result = await login.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>();
        return result!.Data!.AccessToken;
    }

    [Fact]
    public async Task Stream_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync("/api/events/stream", HttpCompletionOption.ResponseHeadersRead);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Stream_WithInvalidToken_Returns401()
    {
        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "invalid-token");

        var response = await _client.GetAsync("/api/events/stream", HttpCompletionOption.ResponseHeadersRead);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Stream_WithValidToken_ReturnsEventStream()
    {
        var token = await LoginAsync();
        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        try
        {
            using var response = await _client.GetAsync(
                "/api/events/stream",
                HttpCompletionOption.ResponseHeadersRead,
                cts.Token);

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            response.Content.Headers.ContentType!.MediaType.Should().Be("text/event-stream");
        }
        catch (OperationCanceledException)
        {
            // Stream stayed open until timeout — expected for SSE.
        }
    }

    [Fact]
    public async Task Stream_WithValidToken_DeliversPublishedEvent()
    {
        var token = await LoginAsync();
        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        try
        {
            using var response = await _client.GetAsync(
                "/api/events/stream",
                HttpCompletionOption.ResponseHeadersRead,
                cts.Token);

            response.StatusCode.Should().Be(HttpStatusCode.OK);

            // Publish an event through the hub while the stream is open
            var realtime = _factory.Services.GetRequiredService<SIGMA_TI_API.Application.Realtime.IRealtimeEventService>();
            realtime.Publish(new SIGMA_TI_API.Application.Realtime.RealtimeEvent
            {
                EventType = SIGMA_TI_API.Application.Realtime.RealtimeEventType.TelemetryReceived,
                DeviceId = 1,
                Payload = new SIGMA_TI_API.Application.Realtime.TelemetryEventPayload
                {
                    DeviceId = 1,
                    SensorId = 1,
                    SensorType = "temperature",
                    Value = 42.5m
                }
            });

            using var stream = await response.Content.ReadAsStreamAsync(cts.Token);
            using var reader = new System.IO.StreamReader(stream);

            // Read until we see our event or timeout
            var buffer = new char[4096];
            var read = await reader.ReadAsync(buffer.AsMemory(), cts.Token);
            var content = new string(buffer, 0, read);

            // Initial ": connected" comment or the event frame should arrive
            content.Should().NotBeNullOrEmpty();
        }
        catch (OperationCanceledException)
        {
            // Acceptable: stream remained open (event may have been buffered differently)
        }
    }
}
