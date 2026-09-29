using SIGMA_TI_API.Infrastructure.Extensions;
using SIGMA_TI_API.Infrastructure.Configuration;
using SIGMA_TI_API.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Serilog;
using Swashbuckle.AspNetCore.SwaggerGen;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Configure Serilog
        Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(builder.Configuration)
            .Enrich.FromLogContext()
            .WriteTo.Console()
            .WriteTo.Debug()
            .CreateLogger();

        builder.Host.UseSerilog();

        // Add services to the container.
        builder.Services.AddControllers();
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();

        // Add infrastructure services
        builder.Services.AddInfrastructure(builder.Configuration);

        // Configure JWT Authentication. AddInfrastructure already validated Jwt settings
        // and throws at startup if the key is missing or too short, so this is never null.
        var jwtSettings = builder.Configuration.GetSection("Jwt").Get<global::SIGMA_TI_API.Infrastructure.Configuration.JwtSettings>()
            ?? throw new InvalidOperationException("JWT settings are not configured.");

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey));

        builder.Services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwtSettings.Issuer,
                ValidAudience = jwtSettings.Audience,
                IssuerSigningKey = key,
                ClockSkew = TimeSpan.Zero
            };
            options.Events = new Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents
            {
                OnAuthenticationFailed = context =>
                {
                    Log.Warning(context.Exception, "Authentication failed");
                    return Task.CompletedTask;
                }
            };
        });

        builder.Services.AddAuthorization(options =>
        {
            // Defense in depth: any endpoint without an explicit [Authorize] still
            // requires an authenticated user, so a missing attribute cannot expose it.
            options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
        });

        builder.Services.AddHealthChecks();

        // CORS: only origins explicitly listed in configuration are allowed.
        // An empty list denies all cross-origin access (secure default).
        const string CorsPolicyName = "ConfiguredOrigins";
        var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? Array.Empty<string>();

        builder.Services.AddCors(options =>
        {
            options.AddPolicy(CorsPolicyName, policy =>
            {
                policy.WithOrigins(allowedOrigins)
                      .AllowAnyHeader()
                      .AllowAnyMethod();
            });
        });

        // Rate limiting: opt-in per endpoint. Only the credential-issuing auth
        // endpoints are throttled, so long-lived streams (e.g. SSE) are unaffected.
        const string AuthRateLimitPolicy = "auth";
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                // Tell the client when it may retry instead of just returning 429.
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    var seconds = (int)Math.Ceiling(retryAfter.TotalSeconds);
                    context.HttpContext.Response.Headers.RetryAfter = seconds.ToString();
                    await Task.CompletedTask;
                }
            };
            options.AddFixedWindowLimiter(AuthRateLimitPolicy, limiter =>
            {
                limiter.PermitLimit = builder.Configuration.GetValue("RateLimiting:AuthPermitLimit", 10);
                limiter.Window = TimeSpan.FromSeconds(
                    builder.Configuration.GetValue("RateLimiting:AuthWindowSeconds", 60));
                limiter.QueueLimit = 0;
                limiter.AutoReplenishment = true;
            });
        });

        builder.Services.AddHttpContextAccessor();

        var app = builder.Build();

        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI(c =>
            {
                c.SwaggerEndpoint("/swagger/v1/swagger.json", "SIGMA-TI API v1");
                c.RoutePrefix = string.Empty;
            });
        }

        // Global error handling middleware
        app.UseMiddleware<SIGMA_TI_API.Middleware.ExceptionHandlingMiddleware>();

        if (!app.Environment.IsDevelopment())
        {
            app.UseHsts();
        }

        app.UseHttpsRedirection();
        app.UseCors(CorsPolicyName);
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();

        // Anonymous so container/orchestrator probes can reach it without a token.
        app.MapHealthChecks("/health").AllowAnonymous();

        await ApplyMigrationsAsync(app);

        Log.Information("SIGMA-TI API starting up");
        await app.RunAsync();
    }

    /// <summary>
    /// Applies pending EF Core migrations, retrying while the database is still
    /// starting up (common when the API and PostgreSQL start together in a container).
    /// The last failure propagates so a misconfigured or unreachable database
    /// prevents the API from starting instead of silently serving 500s.
    /// </summary>
    private static async Task ApplyMigrationsAsync(WebApplication app)
    {
        const int maxAttempts = 10;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                using var scope = app.Services.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<SigmaTiDbContext>();
                await dbContext.Database.MigrateAsync();
                Log.Information("Database migrations applied successfully");
                return;
            }
            catch (Exception ex) when (attempt < maxAttempts)
            {
                Log.Warning(
                    "Database migration attempt {Attempt}/{MaxAttempts} failed: {Message}",
                    attempt, maxAttempts, ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(2 * attempt));
            }
        }
    }
}
