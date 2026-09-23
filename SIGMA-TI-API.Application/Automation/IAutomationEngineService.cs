using System.Collections.Generic;
using SIGMA_TI_API.Application.DTOs.Common;

namespace SIGMA_TI_API.Application.Automation;

public interface IAutomationEngineService
{
    Task<EvaluationResult> EvaluateAsync(
        int deviceId,
        int sensorId,
        string sensorType,
        decimal value,
        CancellationToken cancellationToken = default);
}

public sealed class EvaluationResult
{
    public int RulesEvaluated { get; set; }
    public int RulesMatched { get; set; }
    public int CommandsPublished { get; set; }
    public int RulesSkippedCooldown { get; set; }
    public List<RuleExecutionResult> Executions { get; set; } = new();
}

public sealed class RuleExecutionResult
{
    public int RuleId { get; set; }
    public string RuleName { get; set; } = string.Empty;
    public bool Matched { get; set; }
    public bool CommandPublished { get; set; }
    public string? CommandId { get; set; }
    public string? Error { get; set; }
    public bool SkippedCooldown { get; set; }
}