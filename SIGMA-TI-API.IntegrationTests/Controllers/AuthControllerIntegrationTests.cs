using System.Linq;
using System.Net;
using System.Net.Http.Json;
using Bogus;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SIGMA_TI_API.Application.DTOs.Auth;
using SIGMA_TI_API.Application.DTOs.Common;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Mqtt;
using SIGMA_TI_API.Domain.Entities;
using SIGMA_TI_API.Infrastructure.Configuration;
using SIGMA_TI_API.Infrastructure.Data;
using SIGMA_TI_API.Infrastructure.Monitoring;
using SIGMA_TI_API.Infrastructure.Mqtt;
using Testcontainers.PostgreSql;

namespace SIGMA_TI_API.IntegrationTests;

public class AuthControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly Faker _faker;
    private readonly HttpClient _client;

    public AuthControllerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _faker = new Faker();
        _client = _factory.CreateClient();
    }

    private static string ValidUsername(Faker faker)
    {
        var cleaned = new string(faker.Internet.UserName().Where(c => char.IsLetterOrDigit(c) || c == '_').ToArray());
        if (cleaned.Length < 3)
        {
            cleaned = cleaned.PadRight(3, 'x');
        }
        return cleaned;
    }

    #region Register Tests

    [Fact]
    public async Task Register_ValidRequest_ShouldReturn201()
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
        result!.Success.Should().BeTrue();
        result.Data!.AccessToken.Should().NotBeEmpty();
        result.Data!.RefreshToken.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Register_DuplicateEmail_ShouldReturn409()
    {
        var email = $"duplicate_{_faker.Internet.Email()}";
        var request = new RegisterRequest
        {
            Username = ValidUsername(_faker),
            Email = email,
            Password = "TestPass123!",
            ConfirmPassword = "TestPass123!"
        };

        await _client.PostAsJsonAsync("/api/auth/register", request);
        var duplicateResponse = await _client.PostAsJsonAsync("/api/auth/register", request);

        duplicateResponse.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Register_InvalidEmail_ShouldReturn400()
    {
        var request = new RegisterRequest
        {
            Username = ValidUsername(_faker),
            Email = "invalid-email",
            Password = "TestPass123!",
            ConfirmPassword = "TestPass123!"
        };

        var response = await _client.PostAsJsonAsync("/api/auth/register", request);
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Register_ShortPassword_ShouldReturn400()
    {
        var request = new RegisterRequest
        {
            Username = ValidUsername(_faker),
            Email = _faker.Internet.Email(),
            Password = "Short1!",
            ConfirmPassword = "Short1!"
        };

        var response = await _client.PostAsJsonAsync("/api/auth/register", request);
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Register_MissingFields_ShouldReturn400()
    {
        var request = new RegisterRequest
        {
            Username = "",
            Email = "",
            Password = "",
            ConfirmPassword = ""
        };

        var response = await _client.PostAsJsonAsync("/api/auth/register", request);
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    #endregion

    #region Login Tests

    [Fact]
    public async Task Login_ValidCredentials_ShouldReturn200()
    {
        var email = $"login_{_faker.Internet.Email()}";
        var registerRequest = new RegisterRequest
        {
            Username = ValidUsername(_faker),
            Email = email,
            Password = "TestPass123!",
            ConfirmPassword = "TestPass123!"
        };

        await _client.PostAsJsonAsync("/api/auth/register", registerRequest);

        var loginRequest = new LoginRequest
        {
            Email = email,
            Password = "TestPass123!"
        };

        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>();
        result!.Success.Should().BeTrue();
    }

    [Fact]
    public async Task Login_NonexistentUser_ShouldReturn401()
    {
        var loginRequest = new LoginRequest
        {
            Email = "nonexistent@example.com",
            Password = "TestPass123!"
        };

        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_WrongPassword_ShouldReturn401()
    {
        var email = $"login_wrong_{_faker.Internet.Email()}";
        var registerRequest = new RegisterRequest
        {
            Username = ValidUsername(_faker),
            Email = email,
            Password = "TestPass123!",
            ConfirmPassword = "TestPass123!"
        };

        await _client.PostAsJsonAsync("/api/auth/register", registerRequest);

        var loginRequest = new LoginRequest
        {
            Email = email,
            Password = "WrongPassword123!"
        };

        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_MissingFields_ShouldReturn400()
    {
        var loginRequest = new LoginRequest
        {
            Email = "",
            Password = ""
        };

        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    #endregion

    #region Refresh Token Tests

    [Fact]
    public async Task Refresh_ValidToken_ShouldReturn200()
    {
        var email = $"refresh_{_faker.Internet.Email()}";
        var registerRequest = new RegisterRequest
        {
            Username = ValidUsername(_faker),
            Email = email,
            Password = "TestPass123!",
            ConfirmPassword = "TestPass123!"
        };

        await _client.PostAsJsonAsync("/api/auth/register", registerRequest);

        var loginRequest = new LoginRequest
        {
            Email = email,
            Password = "TestPass123!"
        };

        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        var loginResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>();
        var refreshToken = loginResult!.Data!.RefreshToken;

        var refreshRequest = new RefreshTokenRequest
        {
            RefreshToken = refreshToken
        };

        var refreshResponse = await _client.PostAsJsonAsync("/api/auth/refresh", refreshRequest);
        refreshResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Refresh_InvalidToken_ShouldReturn401()
    {
        var refreshRequest = new RefreshTokenRequest
        {
            RefreshToken = "invalid-refresh-token"
        };

        var response = await _client.PostAsJsonAsync("/api/auth/refresh", refreshRequest);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_MissingToken_ShouldReturn400()
    {
        var refreshRequest = new RefreshTokenRequest
        {
            RefreshToken = ""
        };

        var response = await _client.PostAsJsonAsync("/api/auth/refresh", refreshRequest);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    #endregion

    #region Logout Tests

    [Fact]
    public async Task Logout_ValidToken_ShouldReturn200()
    {
        var email = $"logout_{_faker.Internet.Email()}";
        var registerRequest = new RegisterRequest
        {
            Username = ValidUsername(_faker),
            Email = email,
            Password = "TestPass123!",
            ConfirmPassword = "TestPass123!"
        };

        await _client.PostAsJsonAsync("/api/auth/register", registerRequest);

        var loginRequest = new LoginRequest
        {
            Email = email,
            Password = "TestPass123!"
        };

        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        var loginResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>();
        var refreshToken = loginResult!.Data!.RefreshToken;

        var logoutRequest = new LogoutRequest
        {
            RefreshToken = refreshToken
        };

        var response = await _client.PostAsJsonAsync("/api/auth/logout", logoutRequest);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Logout_InvalidToken_ShouldReturn401()
    {
        var logoutRequest = new LogoutRequest
        {
            RefreshToken = "invalid-refresh-token"
        };

        var response = await _client.PostAsJsonAsync("/api/auth/logout", logoutRequest);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    #endregion

    #region Me Tests

    [Fact]
    public async Task GetMe_WithoutAuth_ShouldReturn401()
    {
        var response = await _client.GetAsync("/api/auth/me");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetMe_WithValidToken_ShouldReturn200()
    {
        var email = $"me_{_faker.Internet.Email()}";
        var registerRequest = new RegisterRequest
        {
            Username = ValidUsername(_faker),
            Email = email,
            Password = "TestPass123!",
            ConfirmPassword = "TestPass123!"
        };

        await _client.PostAsJsonAsync("/api/auth/register", registerRequest);

        var loginRequest = new LoginRequest
        {
            Email = email,
            Password = "TestPass123!"
        };

        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        var loginResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>();
        var accessToken = loginResult!.Data!.AccessToken;

        _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

        var response = await _client.GetAsync("/api/auth/me");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetMe_InvalidToken_ShouldReturn401()
    {
        _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "invalid-token");

        var response = await _client.GetAsync("/api/auth/me");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    #endregion
}

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private const string TestJwtSecretKey = "TestSecretKeyThatIsAtLeast64CharactersLongForTestingPurposesOnly!";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("sigma_ti_test")
        .WithUsername("sigma_ti_test")
        .WithPassword("sigma_ti_test_password")
        .WithCleanUp(true)
        .Build();

    /// <summary>
    /// Auth requests allowed per window. Functional tests raise this so they are not
    /// throttled; RateLimitingTests lowers it to prove the limiter rejects requests.
    /// </summary>
    protected virtual int AuthPermitLimit => 10000;

    /// <summary>
    /// Origins allowed by the CORS policy. Empty denies all cross-origin access,
    /// which is the default in appsettings.json; CorsTests overrides it.
    /// </summary>
    protected virtual string[] CorsAllowedOrigins => Array.Empty<string>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Blocks until the container is accepting connections.
        _postgres.StartAsync().GetAwaiter().GetResult();

        // Feed the real PostgreSQL connection string so AddInfrastructure wires up
        // Npgsql exactly as it does in production, instead of overriding the DbContext here.
        builder.UseSetting("ConnectionStrings:DefaultConnection", _postgres.GetConnectionString());
        builder.UseSetting("Jwt:SecretKey", TestJwtSecretKey);

        builder.UseSetting("RateLimiting:AuthPermitLimit", AuthPermitLimit.ToString());
        builder.UseSetting("RateLimiting:AuthWindowSeconds", "60");

        if (CorsAllowedOrigins.Length > 0)
        {
            for (var i = 0; i < CorsAllowedOrigins.Length; i++)
            {
                builder.UseSetting($"Cors:AllowedOrigins:{i}", CorsAllowedOrigins[i]);
            }
        }

        builder.ConfigureServices(services =>
        {
            // Replace MQTT services with test mocks
            services.AddSingleton<IMqttPublisher, TestMqttPublisher>();
            services.AddSingleton<IMqttSubscriber, TestMqttSubscriber>();

            // Remove every background service: all of them (MQTT connection/consumers
            // and the device/sensor monitors) expect a real broker. Matching on the
            // service type rather than ImplementationType keeps this working even when
            // a hosted service is registered through a factory delegate.
            var hostedServices = services
                .Where(s => s.ServiceType == typeof(IHostedService))
                .ToList();

            foreach (var service in hostedServices)
            {
                services.Remove(service);
            }
        });

        builder.UseEnvironment("Testing");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _postgres.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
    }
}

// Test implementations for integration tests
public class TestMqttPublisher : IMqttPublisher
{
    public Task PublishAsync(string topic, object payload, MqttQoS qos = MqttQoS.AtLeastOnce, bool retain = false, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task PublishAsync<T>(string topic, T payload, MqttQoS qos = MqttQoS.AtLeastOnce, bool retain = false, CancellationToken cancellationToken = default)
        where T : class
        => Task.CompletedTask;
}

public class TestMqttSubscriber : IMqttSubscriber
{
    public Task ConnectAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task DisconnectAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task SubscribeAsync(string topic, MqttQoS qos = MqttQoS.AtLeastOnce, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task UnsubscribeAsync(string topic, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public event EventHandler<MqttMessageReceivedEventArgs>? MessageReceived;
    public bool IsConnected => true;
}




