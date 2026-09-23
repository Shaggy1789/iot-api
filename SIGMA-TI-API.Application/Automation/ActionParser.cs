using System.Text.Json;

namespace SIGMA_TI_API.Application.Automation;

public sealed record ParsedAction
{
    public int ActuatorId { get; init; }
    public string Action { get; init; } = string.Empty;
    public Dictionary<string, object>? Parameters { get; init; }
}

public static class ActionParser
{
    public static ParsedAction Parse(string actionExpression)
    {
        if (string.IsNullOrWhiteSpace(actionExpression))
            throw new ArgumentException("Action expression cannot be empty", nameof(actionExpression));

        var expression = actionExpression.Trim();

        // Try to parse as JSON first (structured format)
        try
        {
            var jsonDoc = JsonDocument.Parse(expression);
            var root = jsonDoc.RootElement;

            if (root.TryGetProperty("actuatorId", out var actuatorIdProp) &&
                root.TryGetProperty("action", out var actionProp))
            {
                var jsonActuatorId = actuatorIdProp.GetInt32();
                var jsonAction = actionProp.GetString() ?? string.Empty;

                var jsonParameters = new Dictionary<string, object>();
                if (root.TryGetProperty("parameters", out var paramsProp) && paramsProp.ValueKind == JsonValueKind.Object)
                {
                    foreach (var prop in paramsProp.EnumerateObject())
                    {
                        jsonParameters[prop.Name] = prop.Value.ValueKind switch
                        {
                            JsonValueKind.String => prop.Value.GetString() ?? string.Empty,
                            JsonValueKind.Number => prop.Value.GetDecimal(),
                            JsonValueKind.True => true,
                            JsonValueKind.False => false,
                            JsonValueKind.Null => null!,
                            _ => prop.Value.ToString()
                        };
                    }
                }

                return new ParsedAction
                {
                    ActuatorId = jsonActuatorId,
                    Action = jsonAction,
                    Parameters = jsonParameters.Count > 0 ? jsonParameters : null
                };
            }
        }
        catch (JsonException)
        {
            // Not JSON, try legacy format
        }

        // Legacy format: "actuatorId:action" or "actuatorId:action:param1=value1,param2=value2"
        var parts = expression.Split(':', 3);
        if (parts.Length < 2)
            throw new ArgumentException($"Invalid action expression format: '{actionExpression}'");

        if (!int.TryParse(parts[0].Trim(), out var legacyActuatorId))
            throw new ArgumentException($"Invalid actuator ID in action expression: '{parts[0]}'");

        var legacyAction = parts[1].Trim();
        var legacyParameters = new Dictionary<string, object>();

        if (parts.Length == 3 && !string.IsNullOrWhiteSpace(parts[2]))
        {
            var paramParts = parts[2].Split(',', StringSplitOptions.RemoveEmptyEntries);
            foreach (var param in paramParts)
            {
                var kv = param.Split('=', 2);
                if (kv.Length == 2)
                {
                    legacyParameters[kv[0].Trim()] = kv[1].Trim();
                }
            }
        }

        return new ParsedAction
        {
            ActuatorId = legacyActuatorId,
            Action = legacyAction,
            Parameters = legacyParameters.Count > 0 ? legacyParameters : null
        };
    }
}