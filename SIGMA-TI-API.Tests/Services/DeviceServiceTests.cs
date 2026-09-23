using Bogus;
using FluentAssertions;
using Moq;
using SIGMA_TI_API.Application.DTOs.Devices;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Services;
using SIGMA_TI_API.Domain.Entities;

namespace SIGMA_TI_API.Tests.Services;

public class DeviceServiceTests
{
    private readonly Mock<IDeviceRepository> _mockDeviceRepository;
    private readonly DeviceService _deviceService;
    private readonly Faker _faker;

    public DeviceServiceTests()
    {
        _mockDeviceRepository = new Mock<IDeviceRepository>();
        _deviceService = new DeviceService(_mockDeviceRepository.Object);
        _faker = new Faker();
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllDevices()
    {
        var devices = new List<Device> { new Device { Id = 1, Name = "TestDevice", IsActive = true } };
        _mockDeviceRepository.Setup(repo => repo.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(devices);
        var result = await _deviceService.GetAllAsync();
        result.Success.Should().BeTrue();
    }

    [Fact]
    public async Task CreateAsync_NewDevice_ShouldReturnDevice()
    {
        var request = new CreateDeviceRequest { Name = "NewDevice", DeviceType = "Sensor", SerialNumber = "SN001" };
        _mockDeviceRepository.Setup(repo => repo.GetBySerialNumberAsync(request.SerialNumber, It.IsAny<CancellationToken>())).ReturnsAsync((Device?)null);
        _mockDeviceRepository.Setup(repo => repo.AddAsync(It.IsAny<Device>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var result = await _deviceService.CreateAsync(request);
        result.Success.Should().BeTrue();
    }

    [Fact]
    public async Task CreateAsync_DuplicateSerial_ShouldReturnError()
    {
        var request = new CreateDeviceRequest { Name = "TestDevice", DeviceType = "Sensor", SerialNumber = "SN001" };
        _mockDeviceRepository.Setup(repo => repo.GetBySerialNumberAsync(request.SerialNumber, It.IsAny<CancellationToken>())).ReturnsAsync(new Device());
        var result = await _deviceService.CreateAsync(request);
        result.Success.Should().BeFalse();
    }
}
