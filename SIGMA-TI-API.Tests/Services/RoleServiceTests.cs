using Bogus;
using FluentAssertions;
using Moq;
using SIGMA_TI_API.Application.DTOs.Roles;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Services;
using SIGMA_TI_API.Domain.Entities;

namespace SIGMA_TI_API.Tests.Services;

public class RoleServiceTests
{
    private readonly Mock<IRoleRepository> _mockRoleRepository;
    private readonly RoleService _roleService;
    private readonly Faker _faker;

    public RoleServiceTests()
    {
        _mockRoleRepository = new Mock<IRoleRepository>();
        _roleService = new RoleService(_mockRoleRepository.Object);
        _faker = new Faker();
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllRoles()
    {
        var roles = new List<Role> { new Role { Id = 1, Name = "Admin", IsActive = true } };
        _mockRoleRepository.Setup(repo => repo.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(roles);
        var result = await _roleService.GetAllAsync();
        result.Success.Should().BeTrue();
        result.Data.Should().HaveCount(1);
    }

    [Fact]
    public async Task CreateAsync_NewRole_ShouldReturnRole()
    {
        var request = new CreateRoleRequest { Name = "NewRole", Description = "Test" };
        _mockRoleRepository.Setup(repo => repo.GetByNameAsync(request.Name, It.IsAny<CancellationToken>())).ReturnsAsync((Role?)null);
        _mockRoleRepository.Setup(repo => repo.AddAsync(It.IsAny<Role>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var result = await _roleService.CreateAsync(request);
        result.Success.Should().BeTrue();
    }

    [Fact]
    public async Task CreateAsync_DuplicateName_ShouldReturnError()
    {
        var request = new CreateRoleRequest { Name = "ExistingRole" };
        _mockRoleRepository.Setup(repo => repo.GetByNameAsync(request.Name, It.IsAny<CancellationToken>())).ReturnsAsync(new Role());
        var result = await _roleService.CreateAsync(request);
        result.Success.Should().BeFalse();
    }
}
