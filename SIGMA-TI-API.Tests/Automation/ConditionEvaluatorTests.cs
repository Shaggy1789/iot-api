using FluentAssertions;
using SIGMA_TI_API.Application.Automation;
using Xunit;

namespace SIGMA_TI_API.Tests.Automation;

public class ConditionParserTests
{
    [Fact]
    public void Parse_GreaterThan_ReturnsParsedCondition()
    {
        var result = ConditionParser.Parse("temperature > 30");

        result.Field.Should().Be("temperature");
        result.Operator.Should().Be(ComparisonOperator.GreaterThan);
        result.Value.Should().Be(30);
    }

    [Fact]
    public void Parse_GreaterThanOrEqual_ReturnsParsedCondition()
    {
        var result = ConditionParser.Parse("temperature >= 30");

        result.Field.Should().Be("temperature");
        result.Operator.Should().Be(ComparisonOperator.GreaterThanOrEqual);
        result.Value.Should().Be(30);
    }

    [Fact]
    public void Parse_LessThan_ReturnsParsedCondition()
    {
        var result = ConditionParser.Parse("humidity < 40");

        result.Field.Should().Be("humidity");
        result.Operator.Should().Be(ComparisonOperator.LessThan);
        result.Value.Should().Be(40);
    }

    [Fact]
    public void Parse_LessThanOrEqual_ReturnsParsedCondition()
    {
        var result = ConditionParser.Parse("pressure <= 1000");

        result.Field.Should().Be("pressure");
        result.Operator.Should().Be(ComparisonOperator.LessThanOrEqual);
        result.Value.Should().Be(1000);
    }

    [Fact]
    public void Parse_Equal_ReturnsParsedCondition()
    {
        var result = ConditionParser.Parse("status == 1");

        result.Field.Should().Be("status");
        result.Operator.Should().Be(ComparisonOperator.Equal);
        result.Value.Should().Be(1);
    }

    [Fact]
    public void Parse_SingleEqual_ReturnsParsedCondition()
    {
        var result = ConditionParser.Parse("status = 1");

        result.Field.Should().Be("status");
        result.Operator.Should().Be(ComparisonOperator.Equal);
        result.Value.Should().Be(1);
    }

    [Fact]
    public void Parse_NotEqual_ReturnsParsedCondition()
    {
        var result = ConditionParser.Parse("status != 0");

        result.Field.Should().Be("status");
        result.Operator.Should().Be(ComparisonOperator.NotEqual);
        result.Value.Should().Be(0);
    }

    [Fact]
    public void Parse_WithSpaces_ReturnsParsedCondition()
    {
        var result = ConditionParser.Parse("  temperature  >  30  ");

        result.Field.Should().Be("temperature");
        result.Operator.Should().Be(ComparisonOperator.GreaterThan);
        result.Value.Should().Be(30);
    }

    [Fact]
    public void Parse_DecimalValue_ReturnsParsedCondition()
    {
        var result = ConditionParser.Parse("temperature > 30.5");

        result.Field.Should().Be("temperature");
        result.Operator.Should().Be(ComparisonOperator.GreaterThan);
        result.Value.Should().Be(30.5m);
    }

    [Fact]
    public void Parse_NegativeValue_ReturnsParsedCondition()
    {
        var result = ConditionParser.Parse("temperature > -10");

        result.Field.Should().Be("temperature");
        result.Operator.Should().Be(ComparisonOperator.GreaterThan);
        result.Value.Should().Be(-10);
    }

    [Fact]
    public void Parse_EmptyExpression_ThrowsArgumentException()
    {
        var act = () => ConditionParser.Parse("");
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Parse_InvalidFormat_ThrowsArgumentException()
    {
        var act = () => ConditionParser.Parse("temperature");
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Parse_InvalidValue_ThrowsArgumentException()
    {
        var act = () => ConditionParser.Parse("temperature > abc");
        act.Should().Throw<ArgumentException>();
    }
}

public class ConditionEvaluatorTests
{
    [Fact]
    public void Evaluate_GreaterThan_True()
    {
        var condition = new ParsedCondition { Field = "temperature", Operator = ComparisonOperator.GreaterThan, Value = 30 };
        var result = ConditionEvaluator.Evaluate(condition, 31);
        result.Should().BeTrue();
    }

    [Fact]
    public void Evaluate_GreaterThan_False()
    {
        var condition = new ParsedCondition { Field = "temperature", Operator = ComparisonOperator.GreaterThan, Value = 30 };
        var result = ConditionEvaluator.Evaluate(condition, 30);
        result.Should().BeFalse();
    }

    [Fact]
    public void Evaluate_GreaterThanOrEqual_True()
    {
        var condition = new ParsedCondition { Field = "temperature", Operator = ComparisonOperator.GreaterThanOrEqual, Value = 30 };
        var result = ConditionEvaluator.Evaluate(condition, 30);
        result.Should().BeTrue();
    }

    [Fact]
    public void Evaluate_GreaterThanOrEqual_True_Greater()
    {
        var condition = new ParsedCondition { Field = "temperature", Operator = ComparisonOperator.GreaterThanOrEqual, Value = 30 };
        var result = ConditionEvaluator.Evaluate(condition, 31);
        result.Should().BeTrue();
    }

    [Fact]
    public void Evaluate_LessThan_True()
    {
        var condition = new ParsedCondition { Field = "humidity", Operator = ComparisonOperator.LessThan, Value = 40 };
        var result = ConditionEvaluator.Evaluate(condition, 39);
        result.Should().BeTrue();
    }

    [Fact]
    public void Evaluate_LessThan_False()
    {
        var condition = new ParsedCondition { Field = "humidity", Operator = ComparisonOperator.LessThan, Value = 40 };
        var result = ConditionEvaluator.Evaluate(condition, 40);
        result.Should().BeFalse();
    }

    [Fact]
    public void Evaluate_LessThanOrEqual_True()
    {
        var condition = new ParsedCondition { Field = "pressure", Operator = ComparisonOperator.LessThanOrEqual, Value = 1000 };
        var result = ConditionEvaluator.Evaluate(condition, 1000);
        result.Should().BeTrue();
    }

    [Fact]
    public void Evaluate_Equal_True()
    {
        var condition = new ParsedCondition { Field = "status", Operator = ComparisonOperator.Equal, Value = 1 };
        var result = ConditionEvaluator.Evaluate(condition, 1);
        result.Should().BeTrue();
    }

    [Fact]
    public void Evaluate_Equal_False()
    {
        var condition = new ParsedCondition { Field = "status", Operator = ComparisonOperator.Equal, Value = 1 };
        var result = ConditionEvaluator.Evaluate(condition, 0);
        result.Should().BeFalse();
    }

    [Fact]
    public void Evaluate_NotEqual_True()
    {
        var condition = new ParsedCondition { Field = "status", Operator = ComparisonOperator.NotEqual, Value = 0 };
        var result = ConditionEvaluator.Evaluate(condition, 1);
        result.Should().BeTrue();
    }

    [Fact]
    public void Evaluate_NotEqual_False()
    {
        var condition = new ParsedCondition { Field = "status", Operator = ComparisonOperator.NotEqual, Value = 0 };
        var result = ConditionEvaluator.Evaluate(condition, 0);
        result.Should().BeFalse();
    }
}