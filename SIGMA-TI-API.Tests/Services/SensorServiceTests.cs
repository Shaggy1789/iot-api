using Bogus;
using FluentAssertions;
using Moq;
using SIGMA_TI_API.Application.DTOs.Sensors;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Services;
using SIGMA_TI_API.Domain.Entities;

namespace SIGMA_TI_API.Tests.Services;

public class SensorServiceTests
{
    private readonly Mock<ISensorRepository> _mockSensorRepository;
    private readonly Mock<IDeviceRepository> _mockDeviceRepository;
    private readonly SensorService _sensorService;
    private readonly Faker _faker;

    public SensorServiceTests()
    {
        _mockSensorRepository = new Mock<ISensorRepository>();
        _mockDeviceRepository = new Mock<IDeviceRepository>();
        _sensorService = new SensorService(_mockSensorRepository.Object);
        _faker = new Faker();
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllSensors()
    {
        var sensors = new List<Sensor> { new Sensor { Id = 1, Name = "TempSensor", IsActive = true } };
        _mockSensorRepository.Setup(repo => repo.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(sensors);
        var result = await _sensorService.GetAllAsync();
        result.Success.Should().BeTrue();
    }

    [Fact]
    public async Task CreateAsync_DeviceNotFound_ShouldReturnError()
    {
        var request = new CreateSensorRequest { Name = "NewSensor", SensorType = "Temperature", DeviceId = 1 };
        _mockDeviceRepository.Setup(repo => repo.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync((Device?)null);
        var result = await _sensorService.CreateAsync(request);
        result.Success.Should().BeFalse();
    }
}
