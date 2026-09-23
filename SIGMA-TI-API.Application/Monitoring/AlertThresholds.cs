using System.Text.Json.Serialization;

namespace SIGMA_TI_API.Application.Monitoring;

public sealed class AlertThresholdRule
{
    public string SensorType { get; set; } = string.Empty;
    public string Field { get; set; } = "value";
    public string Operator { get; set; } = ">";
    public decimal WarningThreshold { get; set; }
    public decimal CriticalThreshold { get; set; }
    public string WarningMessage { get; set; } = string.Empty;
    public string CriticalMessage { get; set; } = string.Empty;
    public bool Enabled { get; set; } = true;
}

public sealed class AlertThresholdsOptions
{
    public const string SectionName = "AlertThresholds";

    public List<AlertThresholdRule> Rules { get; set; } = new();
}