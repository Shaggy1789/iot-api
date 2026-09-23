using System.Globalization;

namespace SIGMA_TI_API.Application.Automation;

public enum ComparisonOperator
{
    GreaterThan,
    GreaterThanOrEqual,
    LessThan,
    LessThanOrEqual,
    Equal,
    NotEqual
}

public sealed record ParsedCondition
{
    public string Field { get; init; } = string.Empty;
    public ComparisonOperator Operator { get; init; }
    public decimal Value { get; init; }
}

public static class ConditionParser
{
    private static readonly char[] OperatorChars = { '>', '<', '=', '!' };
    
    public static ParsedCondition Parse(string conditionExpression)
    {
        if (string.IsNullOrWhiteSpace(conditionExpression))
            throw new ArgumentException("Condition expression cannot be empty", nameof(conditionExpression));

        var expression = conditionExpression.Trim();

        // Try to find the operator (check longer operators first)
        var operators = new[]
        {
            (">=", ComparisonOperator.GreaterThanOrEqual),
            ("<=", ComparisonOperator.LessThanOrEqual),
            ("!=", ComparisonOperator.NotEqual),
            (">", ComparisonOperator.GreaterThan),
            ("<", ComparisonOperator.LessThan),
            ("==", ComparisonOperator.Equal),
            ("=", ComparisonOperator.Equal)
        };

        foreach (var (opStr, op) in operators)
        {
            var index = expression.IndexOf(opStr, StringComparison.Ordinal);
            if (index >= 0)
            {
                var field = expression[..index].Trim();
                var valueStr = expression[(index + opStr.Length)..].Trim();

                if (string.IsNullOrWhiteSpace(field))
                    throw new ArgumentException($"Invalid condition: missing field in '{conditionExpression}'");

                if (string.IsNullOrWhiteSpace(valueStr))
                    throw new ArgumentException($"Invalid condition: missing value in '{conditionExpression}'");

                if (!decimal.TryParse(valueStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var value))
                    throw new ArgumentException($"Invalid condition value: '{valueStr}' is not a valid number");

                return new ParsedCondition
                {
                    Field = field,
                    Operator = op,
                    Value = value
                };
            }
        }

        throw new ArgumentException($"Unsupported or invalid condition expression: '{conditionExpression}'");
    }
}

public static class ConditionEvaluator
{
    public static bool Evaluate(ParsedCondition condition, decimal actualValue)
    {
        return condition.Operator switch
        {
            ComparisonOperator.GreaterThan => actualValue > condition.Value,
            ComparisonOperator.GreaterThanOrEqual => actualValue >= condition.Value,
            ComparisonOperator.LessThan => actualValue < condition.Value,
            ComparisonOperator.LessThanOrEqual => actualValue <= condition.Value,
            ComparisonOperator.Equal => actualValue == condition.Value,
            ComparisonOperator.NotEqual => actualValue != condition.Value,
            _ => false
        };
    }
}