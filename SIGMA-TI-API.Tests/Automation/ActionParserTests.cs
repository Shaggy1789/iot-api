using FluentAssertions;
using SIGMA_TI_API.Application.Automation;
using Xunit;

namespace SIGMA_TI_API.Tests.Automation;

public class ActionParserTests
{
    [Fact]
    public void Parse_JSONFormat_ReturnsParsedAction()
    {
        var json = "{\"actuatorId\": 5, \"action\": \"turn_on\"}";
        var result = ActionParser.Parse(json);

        result.ActuatorId.Should().Be(5);
        result.Action.Should().Be("turn_on");
        result.Parameters.Should().BeNull();
    }

    [Fact]
    public void Parse_JSONWithParameters_ReturnsParsedAction()
    {
        var json = "{\"actuatorId\": 5, \"action\": \"set_speed\", \"parameters\": {\"speed\": 50, \"unit\": \"percent\"}}";
        var result = ActionParser.Parse(json);

        result.ActuatorId.Should().Be(5);
        result.Action.Should().Be("set_speed");
        result.Parameters.Should().NotBeNull();
        result.Parameters!["speed"].Should().Be(50m);
        result.Parameters!["unit"].Should().Be("percent");
    }

    [Fact]
    public void Parse_JSONWithBooleanParameter_ReturnsParsedAction()
    {
        var json = "{\"actuatorId\": 5, \"action\": \"turn_on\", \"parameters\": {\"force\": true}}";
        var result = ActionParser.Parse(json);

        result.ActuatorId.Should().Be(5);
        result.Action.Should().Be("turn_on");
        result.Parameters!["force"].Should().Be(true);
    }

    [Fact]
    public void Parse_JSONWithNumberParameter_ReturnsParsedAction()
    {
        var json = "{\"actuatorId\": 5, \"action\": \"set_value\", \"parameters\": {\"threshold\": 25.5}}";
        var result = ActionParser.Parse(json);

        result.ActuatorId.Should().Be(5);
        result.Action.Should().Be("set_value");
        result.Parameters!["threshold"].Should().Be(25.5m);
    }

    [Fact]
    public void Parse_LegacyFormat_Basic_ReturnsParsedAction()
    {
        var expression = "5:turn_on";
        var result = ActionParser.Parse(expression);

        result.ActuatorId.Should().Be(5);
        result.Action.Should().Be("turn_on");
        result.Parameters.Should().BeNull();
    }

    [Fact]
    public void Parse_LegacyFormat_WithParameters_ReturnsParsedAction()
    {
        var expression = "5:set_speed:speed=50,unit=percent";
        var result = ActionParser.Parse(expression);

        result.ActuatorId.Should().Be(5);
        result.Action.Should().Be("set_speed");
        result.Parameters.Should().NotBeNull();
        result.Parameters!["speed"].Should().Be("50");
        result.Parameters!["unit"].Should().Be("percent");
    }

    [Fact]
    public void Parse_LegacyFormat_WithSpaces_ReturnsParsedAction()
    {
        var expression = " 5 : turn_on : speed = 50 , unit = percent ";
        var result = ActionParser.Parse(expression);

        result.ActuatorId.Should().Be(5);
        result.Action.Should().Be("turn_on");
        result.Parameters.Should().NotBeNull();
        result.Parameters!["speed"].Should().Be("50");
        result.Parameters!["unit"].Should().Be("percent");
    }

    [Fact]
    public void Parse_InvalidFormat_ThrowsArgumentException()
    {
        var act = () => ActionParser.Parse("invalid");
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Parse_EmptyExpression_ThrowsArgumentException()
    {
        var act = () => ActionParser.Parse("");
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Parse_InvalidActuatorId_ThrowsArgumentException()
    {
        var act = () => ActionParser.Parse("abc:turn_on");
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Parse_EmptyExpression_ThrowsArgumentException2()
    {
        var act = () => ActionParser.Parse("   ");
        act.Should().Throw<ArgumentException>();
    }
}