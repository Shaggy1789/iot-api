using Bogus;
using FluentAssertions;
using Moq;
using SIGMA_TI_API.Application.DTOs.Actuators;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Services;
using SIGMA_TI_API.Domain.Entities;

namespace SIGMA_TI_API.Tests.Services;

public class ActuatorServiceTests
{
    private readonly Mock<IActuatorRepository> _mockActuatorRepository;
    private readonly Mock<IDeviceRepository> _mockDeviceRepository;
    private readonly ActuatorService _actuatorService;
    private readonly Faker _faker;

    public ActuatorServiceTests()
    {
        _mockActuatorRepository = new Mock<IActuatorRepository>();
        _mockDeviceRepository = new Mock<IDeviceRepository>();
        _actuatorService = new ActuatorService(_mockActuatorRepository.Object);
        _faker = new Faker();
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllActuators()
    {
        var actuators = new List<Actuator> { new Actuator { Id = 1, Name = "TestActuator", IsActive = true } };
        _mockActuatorRepository.Setup(repo => repo.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(actuators);
        var result = await _actuatorService.GetAllAsync();
        result.Success.Should().BeTrue();
    }

    [Fact]
    public async Task CreateAsync_DeviceNotFound_ShouldReturnError()
    {
        var request = new CreateActuatorRequest { Name = "NewActuator", ActuatorType = "Motor", DeviceId = 1 };
        _mockDeviceRepository.Setup(repo => repo.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync((Device?)null);
        var result = await _actuatorService.CreateAsync(request);
        result.Success.Should().BeFalse();
    }
}
