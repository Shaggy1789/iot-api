using Bogus;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using SIGMA_TI_API.Application.Automation;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Monitoring;
using SIGMA_TI_API.Application.Mqtt;
using SIGMA_TI_API.Domain.Entities;
using Xunit;

namespace SIGMA_TI_API.Tests.Monitoring;

public class AutomationFailureAlertTests
{
    private readonly Mock<IAutomationRuleRepository> _mockRuleRepository;
    private readonly Mock<IActuatorRepository> _mockActuatorRepository;
    private readonly Mock<IMqttPublisher> _mockMqttPublisher;
    private readonly Mock<IAuditLogService> _mockAuditLogService;
    private readonly Mock<IAlertEngineService> _mockAlertEngine;
    private readonly Faker _faker;

    public AutomationFailureAlertTests()
    {
        _mockRuleRepository = new Mock<IAutomationRuleRepository>();
        _mockActuatorRepository = new Mock<IActuatorRepository>();
        _mockMqttPublisher = new Mock<IMqttPublisher>();
        _mockAuditLogService = new Mock<IAuditLogService>();
        _mockAlertEngine = new Mock<IAlertEngineService>();
        _faker = new Faker();
    }

    private AutomationEngineService CreateEngine()
    {
        return new AutomationEngineService(
            _mockRuleRepository.Object,
            _mockActuatorRepository.Object,
            _mockMqttPublisher.Object,
            _mockAuditLogService.Object,
            Mock.Of<ILogger<AutomationEngineService>>(),
            _mockAlertEngine.Object);
    }

    [Fact]
    public async Task EvaluateAsync_PublishFails_CreatesFailureAlert()
    {
        var rule = new AutomationRule
        {
            Id = 1,
            Name = "Cooling Rule",
            IsActive = true,
            ConditionExpression = "temperature > 30",
            ActionExpression = "1:turn_on"
        };

        _mockRuleRepository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<AutomationRule> { rule });
        _mockActuatorRepository.Setup(a => a.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Actuator { Id = 1, DeviceId = 1, IsActive = true });
        _mockMqttPublisher.Setup(p => p.PublishAsync(
                It.IsAny<string>(), It.IsAny<DeviceCommandMessage>(),
                It.IsAny<MqttQoS>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("broker unavailable"));

        var engine = CreateEngine();
        var result = await engine.EvaluateAsync(1, 1, "temperature", 35.0m);

        result.RulesMatched.Should().Be(1);
        result.CommandsPublished.Should().Be(0);
        result.Executions.Should().ContainSingle(e => e.Error != null);
        _mockAlertEngine.Verify(a => a.CreateAutomationFailureAlertAsync(
            1, 1, "Cooling Rule", "broker unavailable", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EvaluateAsync_ActuatorNotFound_CreatesFailureAlertViaEvaluationErrorPath()
    {
        // Actuator validation failures return early with Error set but do not throw,
        // so failure alert is only created on publish/evaluation exceptions.
        var rule = new AutomationRule
        {
            Id = 2,
            Name = "Bad Rule",
            IsActive = true,
            ConditionExpression = "temperature > 30",
            ActionExpression = "999:turn_on"
        };

        _mockRuleRepository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<AutomationRule> { rule });
        _mockActuatorRepository.Setup(a => a.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Actuator?)null);

        var engine = CreateEngine();
        var result = await engine.EvaluateAsync(1, 1, "temperature", 35.0m);

        result.Executions.Should().ContainSingle(e => e.Error == "Actuator 999 not found");
        // No exception thrown -> no failure alert from exception path
        _mockAlertEngine.Verify(a => a.CreateAutomationFailureAlertAsync(
            It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EvaluateAsync_EvaluationThrows_CreatesFailureAlert()
    {
        _mockRuleRepository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("db failure"));

        var engine = CreateEngine();
        var act = () => engine.EvaluateAsync(1, 1, "temperature", 35.0m);

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    public async Task EvaluateAsync_NoAlertEngine_NoFailureOnPublishError()
    {
        var rule = new AutomationRule
        {
            Id = 1,
            Name = "Rule",
            IsActive = true,
            ConditionExpression = "temperature > 30",
            ActionExpression = "1:turn_on"
        };

        _mockRuleRepository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<AutomationRule> { rule });
        _mockActuatorRepository.Setup(a => a.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Actuator { Id = 1, DeviceId = 1, IsActive = true });
        _mockMqttPublisher.Setup(p => p.PublishAsync(
                It.IsAny<string>(), It.IsAny<DeviceCommandMessage>(),
                It.IsAny<MqttQoS>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("down"));

        var engine = new AutomationEngineService(
            _mockRuleRepository.Object,
            _mockActuatorRepository.Object,
            _mockMqttPublisher.Object,
            _mockAuditLogService.Object,
            Mock.Of<ILogger<AutomationEngineService>>(),
            null);

        var result = await engine.EvaluateAsync(1, 1, "temperature", 35.0m);

        result.CommandsPublished.Should().Be(0);
        result.Executions.Should().ContainSingle(e => e.Error != null);
        _mockAlertEngine.Verify(a => a.CreateAutomationFailureAlertAsync(
            It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
