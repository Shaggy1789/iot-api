using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using SIGMA_TI_API.Application.Automation;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Monitoring;
using SIGMA_TI_API.Application.Mqtt;
using SIGMA_TI_API.Application.Realtime;
using SIGMA_TI_API.Application.Services;
using SIGMA_TI_API.Application.Validators;
using SIGMA_TI_API.Infrastructure.Configuration;
using SIGMA_TI_API.Infrastructure.Data;
using SIGMA_TI_API.Infrastructure.Monitoring;
using SIGMA_TI_API.Infrastructure.Mqtt;
using SIGMA_TI_API.Infrastructure.Repositories;
using SIGMA_TI_API.Infrastructure.Services;

namespace SIGMA_TI_API.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var jwtSettings = configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>();
        if (jwtSettings == null)
        {
            throw new InvalidOperationException(
                "JWT settings are not configured. Set the Jwt__SecretKey, Jwt__Issuer " +
                "and Jwt__Audience environment variables.");
        }

        if (string.IsNullOrWhiteSpace(jwtSettings.SecretKey))
        {
            throw new InvalidOperationException(
                "Jwt:SecretKey is not configured. Set the Jwt__SecretKey environment " +
                "variable. The key is never read from appsettings.json.");
        }

        if (System.Text.Encoding.UTF8.GetByteCount(jwtSettings.SecretKey) < 64)
        {
            throw new InvalidOperationException(
                $"Jwt:SecretKey must be at least 64 bytes for HMAC-SHA256 " +
                $"(got {System.Text.Encoding.UTF8.GetByteCount(jwtSettings.SecretKey)}).");
        }

        if (string.IsNullOrWhiteSpace(jwtSettings.Issuer) || string.IsNullOrWhiteSpace(jwtSettings.Audience))
        {
            throw new InvalidOperationException(
                "Jwt:Issuer and Jwt:Audience must both be configured.");
        }

        services.AddSingleton(jwtSettings);

        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is not configured. " +
                "Set the ConnectionStrings__DefaultConnection environment variable.");
        }

        services.AddDbContext<SigmaTiDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql => npgsql.EnableRetryOnFailure()));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<RegisterValidator>();
        services.AddScoped<LoginValidator>();
        services.AddScoped<RefreshTokenValidator>();
        services.AddScoped<LogoutValidator>();

        // Repositories
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IDeviceRepository, DeviceRepository>();
        services.AddScoped<ISensorRepository, SensorRepository>();
        services.AddScoped<IActuatorRepository, ActuatorRepository>();
        services.AddScoped<ITelemetryRepository, TelemetryRepository>();
        services.AddScoped<IAlertRepository, AlertRepository>();
        services.AddScoped<IAutomationRuleRepository, AutomationRuleRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();

        // Services
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IDeviceService, DeviceService>();
        services.AddScoped<ISensorService, SensorService>();
        services.AddScoped<IActuatorService, ActuatorService>();
        services.AddScoped<ITelemetryService, TelemetryService>();
        services.AddScoped<IAlertService, AlertService>();
        services.AddScoped<IAutomationRuleService, AutomationRuleService>();
        services.AddScoped<IAuditLogService, AuditLogService>();
        services.AddScoped<IAutomationEngineService, AutomationEngineService>();

        // Validators
        services.AddScoped<CreateUserRequestValidator>();
        services.AddScoped<UpdateUserRequestValidator>();
        services.AddScoped<ProfileUserRequestValidator>();
        services.AddScoped<CreateRoleRequestValidator>();
        services.AddScoped<UpdateRoleRequestValidator>();
        services.AddScoped<CreateDeviceRequestValidator>();
        services.AddScoped<UpdateDeviceRequestValidator>();
        services.AddScoped<CreateSensorRequestValidator>();
        services.AddScoped<UpdateSensorRequestValidator>();
        services.AddScoped<CreateActuatorRequestValidator>();
        services.AddScoped<UpdateActuatorRequestValidator>();
        services.AddScoped<CreateTelemetryReadingRequestValidator>();
        services.AddScoped<CreateAlertRequestValidator>();
        services.AddScoped<CreateAutomationRuleRequestValidator>();
        services.AddScoped<UpdateAutomationRuleRequestValidator>();
        services.AddScoped<CreateAuditLogRequestValidator>();

        // MQTT
        services.Configure<MqttOptions>(configuration.GetSection(MqttOptions.SectionName));
        // Registered once and shared: the hosted service, IMqttSubscriber and the MQTT
        // health check must all observe the same connection, otherwise the health check
        // reports on a second, never-connected instance.
        services.AddSingleton<MqttConnectionService>();
        services.AddSingleton<IMqttPublisher, MqttPublisher>();
        services.AddSingleton<IMqttSubscriber>(sp => sp.GetRequiredService<MqttConnectionService>());
        services.AddHostedService(sp => sp.GetRequiredService<MqttConnectionService>());
        services.AddHostedService<TelemetryMqttConsumer>();
        services.AddHostedService<DeviceStatusMqttConsumer>();

        // MQTT Health Check
        services.AddHealthChecks()
            .AddCheck<MqttHealthCheck>("mqtt", tags: new[] { "mqtt", "infrastructure" });

        // Monitoring / Alert Engine
        services.Configure<MonitoringOptions>(configuration.GetSection(MonitoringOptions.SectionName));
        services.Configure<AlertThresholdsOptions>(configuration.GetSection(AlertThresholdsOptions.SectionName));
        services.AddScoped<IAlertEngineService, AlertEngineService>();
        services.AddHostedService<DeviceMonitorService>();
        services.AddHostedService<SensorMonitorService>();

        // Realtime Event Hub (SSE) — singleton: shared across all producers/consumers
        services.AddSingleton<IRealtimeEventService, RealtimeEventService>();

        return services;
    }
}
