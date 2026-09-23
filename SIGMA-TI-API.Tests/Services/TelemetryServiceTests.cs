using Bogus;
using FluentAssertions;
using Moq;
using SIGMA_TI_API.Application.DTOs.Telemetry;
using SIGMA_TI_API.Application.DTOs.Common;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Services;
using SIGMA_TI_API.Domain.Entities;

namespace SIGMA_TI_API.Tests.Services;

public class TelemetryServiceTests
{
    private readonly Mock<ITelemetryRepository> _mockRepo;
    private readonly TelemetryService _service;
    private readonly Faker _faker;

    public TelemetryServiceTests()
    {
        _mockRepo = new Mock<ITelemetryRepository>();
        _service = new TelemetryService(_mockRepo.Object);
        _faker = new Faker();
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllReadings()
    {
        var readings = new List<TelemetryReading> { new TelemetryReading { Id = 1, DeviceId = 1, SensorId = 1, Value = 25.5m } };
        _mockRepo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(readings);
        var result = await _service.GetAllAsync();
        result.Success.Should().BeTrue();
        result.Data.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetByIdAsync_ExistingId_ShouldReturnReading()
    {
        _mockRepo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(new TelemetryReading { Id = 1 });
        var result = await _service.GetByIdAsync(1);
        result.Success.Should().BeTrue();
    }

    [Fact]
    public async Task GetByIdAsync_NonExistingId_ShouldReturnError()
    {
        _mockRepo.Setup(r => r.GetByIdAsync(999, It.IsAny<CancellationToken>())).ReturnsAsync((TelemetryReading?)null);
        var result = await _service.GetByIdAsync(999);
        result.Success.Should().BeFalse();
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_ShouldReturnReading()
    {
        var request = new CreateTelemetryReadingRequest { DeviceId = 1, SensorId = 1, Value = 25.5m };
        _mockRepo.Setup(r => r.AddAsync(It.IsAny<TelemetryReading>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var result = await _service.CreateAsync(request);
        result.Success.Should().BeTrue();
    }
}
