using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SIGMA_TI_API.Application.Mqtt;

namespace SIGMA_TI_API.Infrastructure.Mqtt;

public sealed class MqttHealthCheck : IHealthCheck
{
    private readonly MqttConnectionService _mqttConnectionService;
    private readonly MqttOptions _options;
    private readonly ILogger<MqttHealthCheck> _logger;

    public MqttHealthCheck(
        MqttConnectionService mqttConnectionService,
        IOptions<MqttOptions> options,
        ILogger<MqttHealthCheck> logger)
    {
        _mqttConnectionService = mqttConnectionService;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var state = _mqttConnectionService.State;

            return state switch
            {
                MqttConnectionState.Connected => HealthCheckResult.Healthy(
                    "MQTT connection is healthy",
                    new Dictionary<string, object>
                    {
                        ["state"] = state.ToString(),
                        ["host"] = _options.Host,
                        ["port"] = _options.Port,
                        ["clientId"] = _options.ClientId
                    }),

                MqttConnectionState.Connecting => HealthCheckResult.Degraded(
                    "MQTT connection is connecting",
                    null,
                    new Dictionary<string, object>
                    {
                        ["state"] = state.ToString(),
                        ["host"] = _options.Host,
                        ["port"] = _options.Port
                    }),

                MqttConnectionState.Reconnecting => HealthCheckResult.Degraded(
                    "MQTT connection is reconnecting",
                    null,
                    new Dictionary<string, object>
                    {
                        ["state"] = state.ToString(),
                        ["host"] = _options.Host,
                        ["port"] = _options.Port
                    }),

                MqttConnectionState.Disconnected => HealthCheckResult.Unhealthy(
                    "MQTT connection is disconnected",
                    null,
                    new Dictionary<string, object>
                    {
                        ["state"] = state.ToString(),
                        ["host"] = _options.Host,
                        ["port"] = _options.Port
                    }),

                MqttConnectionState.Failed => HealthCheckResult.Unhealthy(
                    "MQTT connection failed after max reconnect attempts",
                    null,
                    new Dictionary<string, object>
                    {
                        ["state"] = state.ToString(),
                        ["host"] = _options.Host,
                        ["port"] = _options.Port
                    }),

                _ => HealthCheckResult.Unhealthy(
                    $"Unknown MQTT state: {state}",
                    null,
                    new Dictionary<string, object>
                    {
                        ["state"] = state.ToString()
                    })
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking MQTT health");
            return HealthCheckResult.Unhealthy("MQTT health check failed", ex);
        }
    }
}