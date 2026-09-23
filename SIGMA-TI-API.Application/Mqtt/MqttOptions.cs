namespace SIGMA_TI_API.Application.Mqtt;

public sealed class MqttOptions
{
    public const string SectionName = "Mqtt";

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 1883;
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string ClientId { get; set; } = "sigma-ti-api";
    public bool UseTls { get; set; } = false;
    public string? CaCertificatePath { get; set; }
    public string? ClientCertificatePath { get; set; }
    public string? ClientCertificatePassword { get; set; }
    public bool AllowInvalidCertificates { get; set; } = false;
    public int KeepAliveSeconds { get; set; } = 60;
    public int ReconnectDelaySeconds { get; set; } = 5;
    public int MaxReconnectDelaySeconds { get; set; } = 60;
    public int ReconnectBackoffMultiplier { get; set; } = 2;
    public int MaxReconnectAttempts { get; set; } = 0;
    public int ConnectionTimeoutSeconds { get; set; } = 10;
    public bool CleanSession { get; set; } = true;
    public int MaxPendingMessages { get; set; } = 1000;
}