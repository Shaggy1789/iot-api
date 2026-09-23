using Bogus;
using FluentAssertions;
using Moq;
using SIGMA_TI_API.Application.DTOs.AutomationRules;
using SIGMA_TI_API.Application.DTOs.Common;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Services;
using SIGMA_TI_API.Domain.Entities;

namespace SIGMA_TI_API.Tests.Services;

public class AutomationRuleServiceTests
{
    private readonly Mock<IAutomationRuleRepository> _mockRepo;
    private readonly AutomationRuleService _service;
    private readonly Faker _faker;

    public AutomationRuleServiceTests()
    {
        _mockRepo = new Mock<IAutomationRuleRepository>();
        _service = new AutomationRuleService(_mockRepo.Object);
        _faker = new Faker();
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllRules()
    {
        var rules = new List<AutomationRule> { new AutomationRule { Id = 1, Name = "Test" } };
        _mockRepo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(rules);
        var result = await _service.GetAllAsync();
        result.Success.Should().BeTrue();
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_ShouldReturnRule()
    {
        var request = new CreateAutomationRuleRequest { Name = "Test", ConditionExpression = "x > 10", ActionExpression = "y = 20" };
        _mockRepo.Setup(r => r.AddAsync(It.IsAny<AutomationRule>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var result = await _service.CreateAsync(request);
        result.Success.Should().BeTrue();
    }

    [Fact]
    public async Task ToggleAsync_ExistingRule_ShouldToggle()
    {
        _mockRepo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(new AutomationRule { Id = 1, IsActive = true });
        _mockRepo.Setup(r => r.UpdateAsync(It.IsAny<AutomationRule>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var result = await _service.ToggleAsync(1);
        result.Success.Should().BeTrue();
        result.Data.Should().BeFalse();
    }
}
