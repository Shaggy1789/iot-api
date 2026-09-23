using Bogus;
using FluentAssertions;
using Moq;
using SIGMA_TI_API.Application.DTOs.Alerts;
using SIGMA_TI_API.Application.DTOs.Common;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Services;
using SIGMA_TI_API.Domain.Entities;

namespace SIGMA_TI_API.Tests.Services;

public class AlertServiceTests
{
    private readonly Mock<IAlertRepository> _mockRepo;
    private readonly AlertService _service;
    private readonly Faker _faker;

    public AlertServiceTests()
    {
        _mockRepo = new Mock<IAlertRepository>();
        _service = new AlertService(_mockRepo.Object);
        _faker = new Faker();
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllAlerts()
    {
        var alerts = new List<Alert> { new Alert { Id = 1, AlertType = "Test" } };
        _mockRepo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(alerts);
        var result = await _service.GetAllAsync();
        result.Success.Should().BeTrue();
    }

    [Fact]
    public async Task GetUnresolvedAsync_ShouldReturnUnresolvedAlerts()
    {
        var alerts = new List<Alert> { new Alert { Id = 1, IsResolved = false } };
        _mockRepo.Setup(r => r.GetUnresolvedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(alerts);
        var result = await _service.GetUnresolvedAsync();
        result.Success.Should().BeTrue();
        result.Data.Should().HaveCount(1);
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_ShouldReturnAlert()
    {
        var request = new CreateAlertRequest { DeviceId = 1, SensorId = 1, AlertType = "Test" };
        _mockRepo.Setup(r => r.AddAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var result = await _service.CreateAsync(request);
        result.Success.Should().BeTrue();
    }

    [Fact]
    public async Task ResolveAsync_ExistingAlert_ShouldReturnResolved()
    {
        _mockRepo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(new Alert { Id = 1, IsResolved = false });
        _mockRepo.Setup(r => r.UpdateAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var result = await _service.ResolveAsync(1);
        result.Success.Should().BeTrue();
        result.Data!.IsResolved.Should().BeTrue();
    }
}
