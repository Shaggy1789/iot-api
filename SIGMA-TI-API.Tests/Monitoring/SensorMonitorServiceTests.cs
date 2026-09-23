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

public class SensorMonitorServiceTests
{
    private readonly Mock<ISensorRepository> _mockSensorRepository;
    private readonly Mock<ITelemetryRepository> _mockTelemetryRepository;
    private readonly Mock<IAlertRepository> _mockAlertRepository;
    private readonly Mock<IMqttPublisher> _mockMqttPublisher;
    private readonly Mock<IAuditLogService> _mockAuditLogService;
    private readonly Mock<IDeviceRepository> _mockDeviceRepository;
    private readonly Mock<IServiceScopeFactory> _mockScopeFactory;
    private readonly Mock<IServiceScope> _mockScope;
    private readonly Mock<IServiceProvider> _mockServiceProvider;

    public SensorMonitorServiceTests()
    {
        _mockSensorRepository = new Mock<ISensorRepository>();
        _mockTelemetryRepository = new Mock<ITelemetryRepository>();
        _mockAlertRepository = new Mock<IAlertRepository>();
        _mockMqttPublisher = new Mock<IMqttPublisher>();
        _mockAuditLogService = new Mock<IAuditLogService>();
        _mockDeviceRepository = new Mock<IDeviceRepository>();
        _mockScopeFactory = new Mock<IServiceScopeFactory>();
        _mockScope = new Mock<IServiceScope>();
        _mockServiceProvider = new Mock<IServiceProvider>();

        _mockScopeFactory.Setup(f => f.CreateScope()).Returns(_mockScope.Object);
        _mockScope.Setup(s => s.ServiceProvider).Returns(_mockServiceProvider.Object);

        _mockServiceProvider.Setup(p => p.GetService(typeof(ISensorRepository))).Returns(_mockSensorRepository.Object);
        _mockServiceProvider.Setup(p => p.GetService(typeof(ITelemetryRepository))).Returns(_mockTelemetryRepository.Object);
        _mockServiceProvider.Setup(p => p.GetService(typeof(IAlertRepository))).Returns(_mockAlertRepository.Object);
        _mockServiceProvider.Setup(p => p.GetService(typeof(IMqttPublisher))).Returns(_mockMqttPublisher.Object);
        _mockServiceProvider.Setup(p => p.GetService(typeof(IAuditLogService))).Returns(_mockAuditLogService.Object);
        _mockServiceProvider.Setup(p => p.GetService(typeof(IDeviceRepository))).Returns(_mockDeviceRepository.Object);

        _mockAuditLogService
            .Setup(a => a.CreateAsync(It.IsAny<CreateAuditLogRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiResponse<AuditLogDto>.SuccessResponse(new AuditLogDto()));

        _mockDeviceRepository
            .Setup(d => d.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Device { Id = 1, Name = "Dev", IsActive = true });
    }

    private SensorMonitorService CreateService(MonitoringOptions? options = null)
    {
        options ??= new MonitoringOptions
        {
            SensorWarningMinutes = 5,
            SensorOfflineMinutes = 10,
            AlertCooldownMinutes = 5,
            EnableSensorOfflineAlerts = true
        };

        return new SensorMonitorService(
            _mockScopeFactory.Object,
            Options.Create(options),
            Mock.Of<ILogger<SensorMonitorService>>());
    }

    private void SetupSensorWithStaleTelemetry(int sensorId, int deviceId, int minutesAgo)
    {
        _mockSensorRepository
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Sensor>
            {
                new Sensor { Id = sensorId, DeviceId = deviceId, Name = "S1", SensorType = "temperature", IsActive = true }
            });

        _mockTelemetryRepository
            .Setup(t => t.GetLatestBySensorIdAsync(sensorId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TelemetryReading
            {
                Id = 1,
                SensorId = sensorId,
                DeviceId = deviceId,
                Value = 25.0m,
                Timestamp = DateTime.UtcNow.AddMinutes(-minutesAgo)
            });
    }

    [Fact]
    public async Task CheckSensors_SilenceWarning_CreatesWarningAlert()
    {
        SetupSensorWithStaleTelemetry(1, 1, 6);
        var service = CreateService();

        await service.CheckSensorsAsync(CancellationToken.None);

        _mockAlertRepository.Verify(a => a.AddAsync(It.Is<Alert>(x =>
            x.AlertType == "SensorOffline_Warning" &&
            x.Severity == AlertSeverity.Warning), It.IsAny<CancellationToken>()), Times.Once);
        _mockMqttPublisher.Verify(p => p.PublishAsync(
            MqttTopics.Devices.Alerts(1),
            It.IsAny<AlertMessage>(),
            MqttQoSPolicy.Alerts,
            false,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CheckSensors_SilenceCritical_CreatesCriticalAlert()
    {
        SetupSensorWithStaleTelemetry(1, 1, 15);
        var service = CreateService();

        await service.CheckSensorsAsync(CancellationToken.None);

        _mockAlertRepository.Verify(a => a.AddAsync(It.Is<Alert>(x =>
            x.AlertType == "SensorOffline_Critical" &&
            x.Severity == AlertSeverity.Critical), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CheckSensors_DuplicateWithinCooldown_SkipsSecondAlert()
    {
        SetupSensorWithStaleTelemetry(1, 1, 6);
        var service = CreateService();

        await service.CheckSensorsAsync(CancellationToken.None);
        await service.CheckSensorsAsync(CancellationToken.None);

        _mockAlertRepository.Verify(a => a.AddAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CheckSensors_RecentTelemetry_NoAlert()
    {
        SetupSensorWithStaleTelemetry(1, 1, 1);
        var service = CreateService();

        await service.CheckSensorsAsync(CancellationToken.None);

        _mockAlertRepository.Verify(a => a.AddAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CheckSensors_NoTelemetry_SkipsSensor()
    {
        _mockSensorRepository
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Sensor>
            {
                new Sensor { Id = 1, DeviceId = 1, Name = "S1", SensorType = "temperature", IsActive = true }
            });

        _mockTelemetryRepository
            .Setup(t => t.GetLatestBySensorIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((TelemetryReading?)null);

        var service = CreateService();

        await service.CheckSensorsAsync(CancellationToken.None);

        _mockAlertRepository.Verify(a => a.AddAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CheckSensors_AlertsDisabled_NoEvaluation()
    {
        SetupSensorWithStaleTelemetry(1, 1, 15);
        var service = CreateService(new MonitoringOptions { EnableSensorOfflineAlerts = false });

        await service.CheckSensorsAsync(CancellationToken.None);

        _mockSensorRepository.Verify(r => r.GetAllAsync(It.IsAny<CancellationToken>()), Times.Never);
        _mockAlertRepository.Verify(a => a.AddAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
