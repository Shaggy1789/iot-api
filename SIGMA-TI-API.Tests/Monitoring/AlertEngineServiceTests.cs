using Bogus;
using FluentAssertions;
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
using Xunit;

namespace SIGMA_TI_API.Tests.Monitoring;

public class AlertEngineServiceTests
{
    private readonly Mock<IAlertRepository> _mockAlertRepository;
    private readonly Mock<ITelemetryRepository> _mockTelemetryRepository;
    private readonly Mock<IDeviceRepository> _mockDeviceRepository;
    private readonly Mock<ISensorRepository> _mockSensorRepository;
    private readonly Mock<IMqttPublisher> _mockMqttPublisher;
    private readonly Mock<IAuditLogService> _mockAuditLogService;
    private readonly Faker _faker;

    public AlertEngineServiceTests()
    {
        _mockAlertRepository = new Mock<IAlertRepository>();
        _mockTelemetryRepository = new Mock<ITelemetryRepository>();
        _mockDeviceRepository = new Mock<IDeviceRepository>();
        _mockSensorRepository = new Mock<ISensorRepository>();
        _mockMqttPublisher = new Mock<IMqttPublisher>();
        _mockAuditLogService = new Mock<IAuditLogService>();
        _faker = new Faker();
    }

    private AlertEngineService CreateEngine(
        MonitoringOptions? monitoringOptions = null,
        AlertThresholdsOptions? thresholdsOptions = null)
    {
        monitoringOptions ??= new MonitoringOptions
        {
            EnableTelemetryThresholdAlerts = true,
            EnableAutomationFailureAlerts = true,
            AlertCooldownMinutes = 5
        };

        thresholdsOptions ??= new AlertThresholdsOptions
        {
            Rules = new List<AlertThresholdRule>
            {
                new AlertThresholdRule
                {
                    SensorType = "temperature",
                    Field = "value",
                    Operator = ">",
                    WarningThreshold = 35,
                    CriticalThreshold = 40,
                    WarningMessage = "Temperature warning: {Value}°C exceeds {WarningThreshold}°C",
                    CriticalMessage = "Temperature critical: {Value}°C exceeds {CriticalThreshold}°C",
                    Enabled = true
                }
            }
        };

        _mockAuditLogService
            .Setup(a => a.CreateAsync(It.IsAny<CreateAuditLogRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiResponse<AuditLogDto>.SuccessResponse(new AuditLogDto()));

        return new AlertEngineService(
            _mockAlertRepository.Object,
            _mockTelemetryRepository.Object,
            _mockDeviceRepository.Object,
            _mockSensorRepository.Object,
            _mockMqttPublisher.Object,
            _mockAuditLogService.Object,
            Options.Create(monitoringOptions),
            Options.Create(thresholdsOptions),
            Mock.Of<ILogger<AlertEngineService>>());
    }

    private void SetupValidDeviceAndSensor(int deviceId, int sensorId, string sensorType)
    {
        _mockDeviceRepository
            .Setup(d => d.GetByIdAsync(deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Device { Id = deviceId, Name = "Dev", IsActive = true });

        _mockSensorRepository
            .Setup(s => s.GetByIdAsync(sensorId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Sensor { Id = sensorId, DeviceId = deviceId, SensorType = sensorType, IsActive = true });
    }

    [Fact]
    public async Task EvaluateTelemetry_WarningThreshold_CreatesWarningAlert()
    {
        SetupValidDeviceAndSensor(1, 1, "temperature");
        var engine = CreateEngine();

        var result = await engine.EvaluateTelemetryAsync(1, 1, "temperature", 36.5m);

        result.RulesEvaluated.Should().Be(1);
        result.AlertsGenerated.Should().Be(1);
        result.AlertsSkippedCooldown.Should().Be(0);
        _mockAlertRepository.Verify(a => a.AddAsync(It.Is<Alert>(x =>
            x.Severity == AlertSeverity.Warning &&
            x.AlertType == "temperature_Warning"), It.IsAny<CancellationToken>()), Times.Once);
        _mockMqttPublisher.Verify(p => p.PublishAsync(
            MqttTopics.Devices.Alerts(1),
            It.IsAny<AlertMessage>(),
            MqttQoSPolicy.Alerts,
            false,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EvaluateTelemetry_CriticalThreshold_CreatesCriticalAlert()
    {
        SetupValidDeviceAndSensor(1, 1, "temperature");
        var engine = CreateEngine();

        var result = await engine.EvaluateTelemetryAsync(1, 1, "temperature", 42.0m);

        result.RulesEvaluated.Should().Be(1);
        result.AlertsGenerated.Should().Be(1);
        _mockAlertRepository.Verify(a => a.AddAsync(It.Is<Alert>(x =>
            x.Severity == AlertSeverity.Critical), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EvaluateTelemetry_BelowThreshold_NoAlert()
    {
        SetupValidDeviceAndSensor(1, 1, "temperature");
        var engine = CreateEngine();

        var result = await engine.EvaluateTelemetryAsync(1, 1, "temperature", 30.0m);

        result.RulesEvaluated.Should().Be(1);
        result.AlertsGenerated.Should().Be(0);
        _mockAlertRepository.Verify(a => a.AddAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EvaluateTelemetry_DuplicateWithinCooldown_Skips()
    {
        SetupValidDeviceAndSensor(1, 1, "temperature");
        var engine = CreateEngine();

        var first = await engine.EvaluateTelemetryAsync(1, 1, "temperature", 36.5m);
        var second = await engine.EvaluateTelemetryAsync(1, 1, "temperature", 37.5m);

        first.AlertsGenerated.Should().Be(1);
        second.AlertsGenerated.Should().Be(0);
        second.AlertsSkippedCooldown.Should().Be(1);
        _mockAlertRepository.Verify(a => a.AddAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EvaluateTelemetry_InvalidDevice_NoAlert()
    {
        _mockDeviceRepository
            .Setup(d => d.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Device?)null);
        var engine = CreateEngine();

        var result = await engine.EvaluateTelemetryAsync(999, 1, "temperature", 42.0m);

        result.RulesEvaluated.Should().Be(0);
        result.AlertsGenerated.Should().Be(0);
        _mockAlertRepository.Verify(a => a.AddAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EvaluateTelemetry_ThresholdsDisabled_NoEvaluation()
    {
        SetupValidDeviceAndSensor(1, 1, "temperature");
        var engine = CreateEngine(new MonitoringOptions { EnableTelemetryThresholdAlerts = false });

        var result = await engine.EvaluateTelemetryAsync(1, 1, "temperature", 42.0m);

        result.RulesEvaluated.Should().Be(0);
        result.AlertsGenerated.Should().Be(0);
    }

    [Fact]
    public async Task EvaluateTelemetry_MqttPublishFails_AlertStillPersisted()
    {
        SetupValidDeviceAndSensor(1, 1, "temperature");
        _mockMqttPublisher
            .Setup(p => p.PublishAsync(It.IsAny<string>(), It.IsAny<AlertMessage>(), It.IsAny<MqttQoS>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("broker down"));
        var engine = CreateEngine();

        var result = await engine.EvaluateTelemetryAsync(1, 1, "temperature", 36.5m);

        // AddAsync runs before PublishAsync, so the alert is persisted even if MQTT fails.
        // CreateAlertAsync returns false on publish failure, so AlertsGenerated stays 0.
        result.RulesEvaluated.Should().Be(1);
        result.AlertsGenerated.Should().Be(0);
        _mockAlertRepository.Verify(a => a.AddAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAutomationFailureAlert_CreatesWarningAlert()
    {
        var engine = CreateEngine();

        var result = await engine.CreateAutomationFailureAlertAsync(1, 10, "Cooling Rule", "actuator offline");

        result.Created.Should().BeTrue();
        result.AlertId.Should().NotBeNull();
        _mockAlertRepository.Verify(a => a.AddAsync(It.Is<Alert>(x =>
            x.AlertType == "AutomationFailure" &&
            x.Severity == AlertSeverity.Warning &&
            x.Message!.Contains("Cooling Rule")), It.IsAny<CancellationToken>()), Times.Once);
        _mockMqttPublisher.Verify(p => p.PublishAsync(
            MqttTopics.Devices.Alerts(1),
            It.IsAny<AlertMessage>(),
            MqttQoSPolicy.Alerts,
            false,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAutomationFailureAlert_DuplicateWithinCooldown_Skips()
    {
        var engine = CreateEngine();

        var first = await engine.CreateAutomationFailureAlertAsync(1, 10, "Cooling Rule", "err");
        var second = await engine.CreateAutomationFailureAlertAsync(1, 10, "Cooling Rule", "err");

        first.Created.Should().BeTrue();
        second.Created.Should().BeFalse();
        _mockAlertRepository.Verify(a => a.AddAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAutomationFailureAlert_Disabled_NoAlert()
    {
        var engine = CreateEngine(new MonitoringOptions { EnableAutomationFailureAlerts = false });

        var result = await engine.CreateAutomationFailureAlertAsync(1, 10, "Rule", "err");

        result.Created.Should().BeFalse();
        _mockAlertRepository.Verify(a => a.AddAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
