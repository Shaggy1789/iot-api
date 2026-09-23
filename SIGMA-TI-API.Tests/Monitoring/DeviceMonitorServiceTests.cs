using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using SIGMA_TI_API.Application.DTOs.AuditLogs;
using SIGMA_TI_API.Application.DTOs.Common;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Monitoring;
using SIGMA_TI_API.Application.Mqtt;
using SIGMA_TI_API.Domain.Entities;
using SIGMA_TI_API.Domain.Enums;
using SIGMA_TI_API.Infrastructure.Monitoring;
using Xunit;

namespace SIGMA_TI_API.Tests.Monitoring;

public class DeviceMonitorServiceTests
{
    private readonly Mock<IDeviceRepository> _mockDeviceRepository;
    private readonly Mock<IAlertRepository> _mockAlertRepository;
    private readonly Mock<IMqttPublisher> _mockMqttPublisher;
    private readonly Mock<IAuditLogService> _mockAuditLogService;
    private readonly Mock<IServiceScopeFactory> _mockScopeFactory;
    private readonly Mock<IServiceScope> _mockScope;
    private readonly Mock<IServiceProvider> _mockServiceProvider;

    public DeviceMonitorServiceTests()
    {
        _mockDeviceRepository = new Mock<IDeviceRepository>();
        _mockAlertRepository = new Mock<IAlertRepository>();
        _mockMqttPublisher = new Mock<IMqttPublisher>();
        _mockAuditLogService = new Mock<IAuditLogService>();
        _mockScopeFactory = new Mock<IServiceScopeFactory>();
        _mockScope = new Mock<IServiceScope>();
        _mockServiceProvider = new Mock<IServiceProvider>();

        _mockScopeFactory.Setup(f => f.CreateScope()).Returns(_mockScope.Object);
        _mockScope.Setup(s => s.ServiceProvider).Returns(_mockServiceProvider.Object);

        _mockServiceProvider.Setup(p => p.GetService(typeof(IDeviceRepository))).Returns(_mockDeviceRepository.Object);
        _mockServiceProvider.Setup(p => p.GetService(typeof(IAlertRepository))).Returns(_mockAlertRepository.Object);
        _mockServiceProvider.Setup(p => p.GetService(typeof(IMqttPublisher))).Returns(_mockMqttPublisher.Object);
        _mockServiceProvider.Setup(p => p.GetService(typeof(IAuditLogService))).Returns(_mockAuditLogService.Object);

        _mockAuditLogService
            .Setup(a => a.CreateAsync(It.IsAny<CreateAuditLogRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiResponse<AuditLogDto>.SuccessResponse(new AuditLogDto()));
    }

    private DeviceMonitorService CreateService(MonitoringOptions? options = null)
    {
        options ??= new MonitoringOptions
        {
            DeviceWarningMinutes = 2,
            DeviceOfflineMinutes = 5,
            DeviceCriticalMinutes = 10,
            AlertCooldownMinutes = 5,
            EnableDeviceOfflineAlerts = true
        };

        return new DeviceMonitorService(
            _mockScopeFactory.Object,
            Options.Create(options),
            Mock.Of<ILogger<DeviceMonitorService>>());
    }

    [Fact]
    public async Task CheckDevices_WarningThreshold_CreatesInfoAlert()
    {
        _mockDeviceRepository
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Device>
            {
                new Device { Id = 1, Name = "Dev", IsActive = true, LastSeen = DateTime.UtcNow.AddMinutes(-3) }
            });
        var service = CreateService();

        await service.CheckDevicesAsync(CancellationToken.None);

        _mockAlertRepository.Verify(a => a.AddAsync(It.Is<Alert>(x =>
            x.AlertType == "DeviceOffline_Info" &&
            x.Severity == AlertSeverity.Info), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CheckDevices_OfflineThreshold_CreatesWarningAlert()
    {
        _mockDeviceRepository
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Device>
            {
                new Device { Id = 1, Name = "Dev", IsActive = true, LastSeen = DateTime.UtcNow.AddMinutes(-6) }
            });
        var service = CreateService();

        await service.CheckDevicesAsync(CancellationToken.None);

        _mockAlertRepository.Verify(a => a.AddAsync(It.Is<Alert>(x =>
            x.AlertType == "DeviceOffline_Warning" &&
            x.Severity == AlertSeverity.Warning), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CheckDevices_CriticalThreshold_CreatesCriticalAlert()
    {
        _mockDeviceRepository
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Device>
            {
                new Device { Id = 1, Name = "Dev", IsActive = true, LastSeen = DateTime.UtcNow.AddMinutes(-15) }
            });
        var service = CreateService();

        await service.CheckDevicesAsync(CancellationToken.None);

        _mockAlertRepository.Verify(a => a.AddAsync(It.Is<Alert>(x =>
            x.AlertType == "DeviceOffline_Critical" &&
            x.Severity == AlertSeverity.Critical), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CheckDevices_DuplicateWithinCooldown_SkipsSecondAlert()
    {
        _mockDeviceRepository
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Device>
            {
                new Device { Id = 1, Name = "Dev", IsActive = true, LastSeen = DateTime.UtcNow.AddMinutes(-6) }
            });
        var service = CreateService();

        await service.CheckDevicesAsync(CancellationToken.None);
        await service.CheckDevicesAsync(CancellationToken.None);

        _mockAlertRepository.Verify(a => a.AddAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CheckDevices_RecentlySeen_NoAlert()
    {
        _mockDeviceRepository
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Device>
            {
                new Device { Id = 1, Name = "Dev", IsActive = true, LastSeen = DateTime.UtcNow.AddSeconds(-30) }
            });
        var service = CreateService();

        await service.CheckDevicesAsync(CancellationToken.None);

        _mockAlertRepository.Verify(a => a.AddAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CheckDevices_AlertsDisabled_NoEvaluation()
    {
        _mockDeviceRepository
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Device>
            {
                new Device { Id = 1, Name = "Dev", IsActive = true, LastSeen = DateTime.UtcNow.AddMinutes(-15) }
            });
        var service = CreateService(new MonitoringOptions { EnableDeviceOfflineAlerts = false });

        await service.CheckDevicesAsync(CancellationToken.None);

        _mockDeviceRepository.Verify(r => r.GetAllAsync(It.IsAny<CancellationToken>()), Times.Never);
        _mockAlertRepository.Verify(a => a.AddAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
