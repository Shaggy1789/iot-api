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
            throw new InvalidOperationException("JWT settings are not configured.");
        }

        services.AddSingleton(jwtSettings);

        services.AddDbContext<SigmaTiDbContext>(options =>
            options.UseSqlite(configuration.GetConnectionString("DefaultConnection") ?? "Data Source=sigma-ti.db"));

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
        services.AddSingleton<IMqttPublisher, MqttPublisher>();
        services.AddSingleton<IMqttSubscriber, MqttConnectionService>();
        services.AddHostedService<MqttConnectionService>();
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
