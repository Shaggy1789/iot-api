using Bogus;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using SIGMA_TI_API.Application.Automation;
using SIGMA_TI_API.Application.DTOs.AuditLogs;
using SIGMA_TI_API.Application.DTOs.Common;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Mqtt;
using SIGMA_TI_API.Domain.Entities;
using Xunit;

namespace SIGMA_TI_API.Tests.Automation;

public class AutomationEngineServiceTests
{
    private readonly Mock<IAutomationRuleRepository> _mockRuleRepository;
    private readonly Mock<IActuatorRepository> _mockActuatorRepository;
    private readonly Mock<IMqttPublisher> _mockMqttPublisher;
    private readonly Mock<IAuditLogService> _mockAuditLogService;
    private readonly Faker _faker;

    public AutomationEngineServiceTests()
    {
        _mockRuleRepository = new Mock<IAutomationRuleRepository>();
        _mockActuatorRepository = new Mock<IActuatorRepository>();
        _mockMqttPublisher = new Mock<IMqttPublisher>();
        _mockAuditLogService = new Mock<IAuditLogService>();
        _faker = new Faker();
    }

    private AutomationEngineService CreateEngine()
    {
        return new AutomationEngineService(
            _mockRuleRepository.Object,
            _mockActuatorRepository.Object,
            Mock.Of<IMqttPublisher>(),
            Mock.Of<IAuditLogService>(),
            Mock.Of<ILogger<AutomationEngineService>>());
    }

    [Fact]
    public async Task EvaluateAsync_NoActiveRules_ReturnsZeroEvaluated()
    {
        _mockRuleRepository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<AutomationRule>());

        var engine = CreateEngine();
        var result = await engine.EvaluateAsync(1, 1, "temperature", 25.5m);

        result.RulesEvaluated.Should().Be(0);
        result.RulesMatched.Should().Be(0);
        result.CommandsPublished.Should().Be(0);
    }

    [Fact]
    public async Task EvaluateAsync_RuleFieldDoesNotMatchSensorType_SkipsRule()
    {
        var rule = new AutomationRule
        {
            Id = 1,
            Name = "Test Rule",
            IsActive = true,
            ConditionExpression = "humidity > 40",
            ActionExpression = "1:turn_on"
        };

        _mockRuleRepository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<AutomationRule> { rule });

        var engine = CreateEngine();
        var result = await engine.EvaluateAsync(1, 1, "temperature", 35.0m);

        result.RulesEvaluated.Should().Be(1);
        result.RulesMatched.Should().Be(0);
        result.CommandsPublished.Should().Be(0);
    }

    [Fact]
    public async Task EvaluateAsync_ConditionNotMet_RuleSkipped()
    {
        var rule = new AutomationRule
        {
            Id = 1,
            Name = "Test Rule",
            IsActive = true,
            ConditionExpression = "temperature > 30",
            ActionExpression = "1:turn_on"
        };

        _mockRuleRepository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<AutomationRule> { rule });

        var engine = CreateEngine();
        var result = await engine.EvaluateAsync(1, 1, "temperature", 25.0m);

        result.RulesEvaluated.Should().Be(1);
        result.RulesMatched.Should().Be(0);
        result.CommandsPublished.Should().Be(0);
    }

    [Fact]
    public async Task EvaluateAsync_ConditionMet_ActuatorNotFound_RuleError()
    {
        var rule = new AutomationRule
        {
            Id = 1,
            Name = "Test Rule",
            IsActive = true,
            ConditionExpression = "temperature > 30",
            ActionExpression = "999:turn_on"
        };

        _mockRuleRepository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<AutomationRule> { rule });
        _mockActuatorRepository.Setup(r => r.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Actuator?)null);

        var engine = CreateEngine();
        var result = await engine.EvaluateAsync(1, 1, "temperature", 35.0m);

        result.RulesEvaluated.Should().Be(1);
        result.RulesMatched.Should().Be(1);
        result.CommandsPublished.Should().Be(0);
        result.Executions.Should().ContainSingle(e => e.Error == "Actuator 999 not found");
    }

    [Fact]
    public async Task EvaluateAsync_ConditionMet_ActuatorWrongDevice_RuleError()
    {
        var rule = new AutomationRule
        {
            Id = 1,
            Name = "Test Rule",
            IsActive = true,
            ConditionExpression = "temperature > 30",
            ActionExpression = "1:turn_on"
        };

        var actuator = new Actuator { Id = 1, DeviceId = 2, IsActive = true };

        _mockRuleRepository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<AutomationRule> { rule });
        _mockActuatorRepository.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(actuator);

        var engine = CreateEngine();
        var result = await engine.EvaluateAsync(1, 1, "temperature", 35.0m);

        result.RulesEvaluated.Should().Be(1);
        result.RulesMatched.Should().Be(1);
        result.CommandsPublished.Should().Be(0);
        result.Executions.Should().ContainSingle(e => e.Error!.Contains("belongs to device 2"));
    }

    [Fact]
    public async Task EvaluateAsync_ConditionMet_ActuatorInactive_RuleError()
    {
        var rule = new AutomationRule
        {
            Id = 1,
            Name = "Test Rule",
            IsActive = true,
            ConditionExpression = "temperature > 30",
            ActionExpression = "1:turn_on"
        };

        var actuator = new Actuator { Id = 1, DeviceId = 1, IsActive = false };

        _mockRuleRepository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<AutomationRule> { rule });
        _mockActuatorRepository.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(actuator);

        var engine = CreateEngine();
        var result = await engine.EvaluateAsync(1, 1, "temperature", 35.0m);

        result.RulesEvaluated.Should().Be(1);
        result.RulesMatched.Should().Be(1);
        result.CommandsPublished.Should().Be(0);
        result.Executions.Should().ContainSingle(e => e.Error == "Actuator 1 is inactive");
    }

    [Fact]
    public async Task EvaluateAsync_ConditionMet_ActuatorValid_CommandPublished()
    {
        var rule = new AutomationRule
        {
            Id = 1,
            Name = "Test Rule",
            IsActive = true,
            ConditionExpression = "temperature > 30",
            ActionExpression = "1:turn_on"
        };

        var actuator = new Actuator { Id = 1, DeviceId = 1, IsActive = true };

        _mockRuleRepository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<AutomationRule> { rule });
        _mockActuatorRepository.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(actuator);
        _mockMqttPublisher.Setup(p => p.PublishAsync(
            It.IsAny<string>(),
            It.IsAny<DeviceCommandMessage>(),
            It.IsAny<MqttQoS>(),
            It.IsAny<bool>(),
            It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var engine = new AutomationEngineService(
            _mockRuleRepository.Object,
            _mockActuatorRepository.Object,
            _mockMqttPublisher.Object,
            Mock.Of<IAuditLogService>(),
            Mock.Of<ILogger<AutomationEngineService>>());

        var result = await engine.EvaluateAsync(1, 1, "temperature", 35.0m);

        result.RulesEvaluated.Should().Be(1);
        result.RulesMatched.Should().Be(1);
        result.CommandsPublished.Should().Be(1);
        result.Executions.Should().ContainSingle(e => e.CommandPublished && e.CommandId != null);
    }

    [Fact]
    public async Task EvaluateAsync_MultipleRules_AllEvaluated()
    {
        var rule1 = new AutomationRule { Id = 1, Name = "Rule 1", IsActive = true, ConditionExpression = "temperature > 30", ActionExpression = "1:turn_on" };
        var rule2 = new AutomationRule { Id = 2, Name = "Rule 2", IsActive = true, ConditionExpression = "temperature > 40", ActionExpression = "2:turn_on" };
        var rule3 = new AutomationRule { Id = 3, Name = "Rule 3", IsActive = false, ConditionExpression = "temperature > 50", ActionExpression = "3:turn_on" };

        var actuator1 = new Actuator { Id = 1, DeviceId = 1, IsActive = true };
        var actuator2 = new Actuator { Id = 2, DeviceId = 1, IsActive = true };

        _mockRuleRepository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<AutomationRule> { rule1, rule2, rule3 });
        _mockActuatorRepository.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(actuator1);
        _mockActuatorRepository.Setup(r => r.GetByIdAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(actuator2);
        _mockMqttPublisher.Setup(p => p.PublishAsync(
            It.IsAny<string>(),
            It.IsAny<DeviceCommandMessage>(),
            It.IsAny<MqttQoS>(),
            It.IsAny<bool>(),
            It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var engine = new AutomationEngineService(
            _mockRuleRepository.Object,
            _mockActuatorRepository.Object,
            _mockMqttPublisher.Object,
            Mock.Of<IAuditLogService>(),
            Mock.Of<ILogger<AutomationEngineService>>());

        var result = await engine.EvaluateAsync(1, 1, "temperature", 45.0m);

        result.RulesEvaluated.Should().Be(2);
        result.RulesMatched.Should().Be(2);
        result.CommandsPublished.Should().Be(2);
    }
}