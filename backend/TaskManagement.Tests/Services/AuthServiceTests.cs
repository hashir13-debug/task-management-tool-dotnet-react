using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using TaskManagement.API.DTOs;
using TaskManagement.API.Middleware;
using TaskManagement.API.Models;
using TaskManagement.API.Repositories;
using TaskManagement.API.Services;
using Xunit;

namespace TaskManagement.Tests.Services;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _userRepoMock;
    private readonly Mock<ILogger<AuthService>> _loggerMock;
    private readonly AuthService _authService;

    public AuthServiceTests()
    {
        _userRepoMock = new Mock<IUserRepository>();
        _loggerMock = new Mock<ILogger<AuthService>>();

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JwtSettings:SecretKey"] = "SuperSecretUnitTestKey_AtLeast32CharsLong!",
                ["JwtSettings:Issuer"] = "TestIssuer",
                ["JwtSettings:Audience"] = "TestAudience",
                ["JwtSettings:ExpiryMinutes"] = "60"
            })
            .Build();

        _authService = new AuthService(_userRepoMock.Object, config, _loggerMock.Object);
    }

    [Fact]
    public async Task RegisterAsync_CreatesUserAndReturnsJwtToken()
    {
        var request = new RegisterRequestDto
        {
            FullName = "Muhammad Hashir",
            Email = "hashir@test.com",
            Password = "Password@123"
        };

        _userRepoMock.Setup(r => r.ExistsByEmailAsync("hashir@test.com")).ReturnsAsync(false);
        _userRepoMock.Setup(r => r.CreateAsync(It.IsAny<User>()))
            .ReturnsAsync((User u) => { u.Id = 10; return u; });

        var response = await _authService.RegisterAsync(request);

        Assert.NotEmpty(response.Token);
        Assert.Equal(10, response.User.Id);
        Assert.Equal(UserRoles.User, response.User.Role);
    }

    [Fact]
    public async Task RegisterAsync_ThrowsConflict_WhenEmailAlreadyExists()
    {
        var request = new RegisterRequestDto
        {
            FullName = "Duplicate User",
            Email = "dup@test.com",
            Password = "Password@123"
        };

        _userRepoMock.Setup(r => r.ExistsByEmailAsync("dup@test.com")).ReturnsAsync(true);

        var ex = await Assert.ThrowsAsync<AppException>(() => _authService.RegisterAsync(request));
        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task LoginAsync_ReturnsToken_WhenCredentialsAreValid()
    {
        var user = new User
        {
            Id = 1,
            FullName = "Admin",
            Email = "admin@taskflow.io",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
            Role = UserRoles.Admin
        };

        _userRepoMock.Setup(r => r.GetByEmailAsync("admin@taskflow.io")).ReturnsAsync(user);

        var response = await _authService.LoginAsync(new LoginRequestDto
        {
            Email = "admin@taskflow.io",
            Password = "Admin@123"
        });

        Assert.NotEmpty(response.Token);
        Assert.Equal(UserRoles.Admin, response.User.Role);
    }

    [Fact]
    public async Task LoginAsync_ThrowsUnauthorized_WhenPasswordIsWrong()
    {
        var user = new User
        {
            Id = 1,
            Email = "admin@taskflow.io",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123")
        };

        _userRepoMock.Setup(r => r.GetByEmailAsync("admin@taskflow.io")).ReturnsAsync(user);

        var ex = await Assert.ThrowsAsync<AppException>(() => _authService.LoginAsync(new LoginRequestDto
        {
            Email = "admin@taskflow.io",
            Password = "WrongPassword"
        }));

        Assert.Equal(401, ex.StatusCode);
    }
}
