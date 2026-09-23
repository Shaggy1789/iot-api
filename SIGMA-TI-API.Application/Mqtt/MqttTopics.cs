namespace SIGMA_TI_API.Application.Mqtt;

public static class MqttTopics
{
    private const string BasePrefix = "sigma";

    public static class Devices
    {
        public static string Status(int deviceId) => $"{BasePrefix}/devices/{deviceId}/status";
        public static string Telemetry(int deviceId) => $"{BasePrefix}/devices/{deviceId}/telemetry";
        public static string Alerts(int deviceId) => $"{BasePrefix}/devices/{deviceId}/alerts";
        public static string Commands(int deviceId) => $"{BasePrefix}/devices/{deviceId}/commands";
        public static string Responses(int deviceId) => $"{BasePrefix}/devices/{deviceId}/responses";
        public static string CommandsResponse(int deviceId) => $"{BasePrefix}/devices/{deviceId}/commands/response";

        public static string StatusWildcard => $"{BasePrefix}/devices/+/status";
        public static string TelemetryWildcard => $"{BasePrefix}/devices/+/telemetry";
        public static string AlertsWildcard => $"{BasePrefix}/devices/+/alerts";
        public static string ResponsesWildcard => $"{BasePrefix}/devices/+/responses";
        public static string AllWildcard => $"{BasePrefix}/devices/#";
    }

    public static class System
    {
        public static string HealthCheck => $"{BasePrefix}/system/health";
        public static string Logs => $"{BasePrefix}/system/logs";
    }

    public static bool IsDeviceTopic(string topic)
    {
        return topic.StartsWith($"{BasePrefix}/devices/", StringComparison.OrdinalIgnoreCase);
    }

    public static int? ExtractDeviceId(string topic)
    {
        if (!IsDeviceTopic(topic))
            return null;

        var parts = topic.Split('/');
        if (parts.Length >= 3 && int.TryParse(parts[2], out var deviceId))
            return deviceId;

        return null;
    }

    public static string? ExtractSubTopic(string topic)
    {
        if (!IsDeviceTopic(topic))
            return null;

        var parts = topic.Split('/');
        if (parts.Length >= 4)
            return parts[3];

        return null;
    }
}

public enum MqttQoS
{
    AtMostOnce = 0,
    AtLeastOnce = 1,
    ExactlyOnce = 2
}

public static class MqttQoSPolicy
{
    public static MqttQoS Telemetry => MqttQoS.AtLeastOnce;
    public static MqttQoS Commands => MqttQoS.AtLeastOnce;
    public static MqttQoS Status => MqttQoS.AtLeastOnce;
    public static MqttQoS Responses => MqttQoS.AtLeastOnce;
    public static MqttQoS Alerts => MqttQoS.AtLeastOnce;

    public static bool ShouldRetain(string topic)
    {
        return topic.EndsWith("/status", StringComparison.OrdinalIgnoreCase);
    }
}