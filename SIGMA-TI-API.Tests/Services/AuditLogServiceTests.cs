using Bogus;
using FluentAssertions;
using Moq;
using SIGMA_TI_API.Application.DTOs.AuditLogs;
using SIGMA_TI_API.Application.DTOs.Common;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Services;
using SIGMA_TI_API.Domain.Entities;

namespace SIGMA_TI_API.Tests.Services;

public class AuditLogServiceTests
{
    private readonly Mock<IAuditLogRepository> _mockRepo;
    private readonly AuditLogService _service;
    private readonly Faker _faker;

    public AuditLogServiceTests()
    {
        _mockRepo = new Mock<IAuditLogRepository>();
        _service = new AuditLogService(_mockRepo.Object);
        _faker = new Faker();
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllLogs()
    {
        var logs = new List<AuditLog> { new AuditLog { Id = 1, Action = "Create" } };
        _mockRepo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(logs);
        var result = await _service.GetAllAsync();
        result.Success.Should().BeTrue();
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_ShouldReturnLog()
    {
        var request = new CreateAuditLogRequest { UserId = 1, Action = "Test", EntityType = "Device", EntityId = 1 };
        _mockRepo.Setup(r => r.AddAsync(It.IsAny<AuditLog>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var result = await _service.CreateAsync(request);
        result.Success.Should().BeTrue();
    }
}
