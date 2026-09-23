using Bogus;
using FluentAssertions;
using Moq;
using SIGMA_TI_API.Application.DTOs.Users;
using SIGMA_TI_API.Application.DTOs.Common;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Services;
using SIGMA_TI_API.Domain.Entities;
using SIGMA_TI_API.Infrastructure.Services;

namespace SIGMA_TI_API.Tests.Services;

public class UserServiceTests
{
    private readonly Mock<IUserRepository> _mockUserRepository;
    private readonly Mock<IPasswordHasher> _mockPasswordHasher;
    private readonly UserService _userService;
    private readonly Faker _faker;

    public UserServiceTests()
    {
        _mockUserRepository = new Mock<IUserRepository>();
        _mockPasswordHasher = new Mock<IPasswordHasher>();
        _faker = new Faker();
        _userService = new UserService(_mockUserRepository.Object, _mockPasswordHasher.Object);
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllUsers()
    {
        var users = new List<User> { new User { Id = 1, Username = "test", Email = "test@test.com", IsActive = true } };
        _mockUserRepository.Setup(repo => repo.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(users);
        var result = await _userService.GetAllAsync();
        result.Success.Should().BeTrue();
        result.Data.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetByIdAsync_ExistingUser_ShouldReturnUser()
    {
        var user = new User { Id = 1, Username = "test", Email = "test@test.com", IsActive = true };
        _mockUserRepository.Setup(repo => repo.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        var result = await _userService.GetByIdAsync(1);
        result.Success.Should().BeTrue();
        result.Data!.Username.Should().Be("test");
    }

    [Fact]
    public async Task GetByIdAsync_NonExistingUser_ShouldReturnError()
    {
        _mockUserRepository.Setup(repo => repo.GetByIdAsync(999, It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);
        var result = await _userService.GetByIdAsync(999);
        result.Success.Should().BeFalse();
    }

    [Fact]
    public async Task CreateAsync_NewUser_ShouldReturnUser()
    {
        var request = new CreateUserRequest { Username = "testuser", Email = "test@test.com", Password = "TestPass123!" };
        _mockUserRepository.Setup(repo => repo.GetByEmailAsync(request.Email, It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);
        _mockPasswordHasher.Setup(h => h.Hash(request.Password)).Returns("hashed-password");
        _mockUserRepository.Setup(repo => repo.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var result = await _userService.CreateAsync(request);
        result.Success.Should().BeTrue();
        _mockPasswordHasher.Verify(h => h.Hash(request.Password), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_DuplicateEmail_ShouldReturnError()
    {
        var request = new CreateUserRequest { Username = "testuser", Email = "test@test.com", Password = "TestPass123!" };
        _mockUserRepository.Setup(repo => repo.GetByEmailAsync(request.Email, It.IsAny<CancellationToken>())).ReturnsAsync(new User());
        var result = await _userService.CreateAsync(request);
        result.Success.Should().BeFalse();
    }

    [Fact]
    public async Task UpdateAsync_ExistingUser_ShouldReturnUser()
    {
        var user = new User { Id = 1, Username = "olduser", Email = "old@test.com", IsActive = true };
        _mockUserRepository.Setup(repo => repo.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        var request = new UpdateUserRequest { Username = "newuser" };
        _mockUserRepository.Setup(repo => repo.UpdateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var result = await _userService.UpdateAsync(1, request);
        result.Success.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteAsync_ExistingUser_ShouldReturnSuccess()
    {
        var user = new User { Id = 1, IsActive = true };
        _mockUserRepository.Setup(repo => repo.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _mockUserRepository.Setup(repo => repo.UpdateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var result = await _userService.DeleteAsync(1);
        result.Success.Should().BeTrue();
        result.Data.Should().BeTrue();
    }
}
