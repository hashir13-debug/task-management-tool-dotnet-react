using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using TaskManagement.API.Controllers;
using TaskManagement.API.DTOs;
using TaskManagement.API.Models;
using TaskManagement.API.Services;
using Xunit;

namespace TaskManagement.Tests.Controllers;

public class AuthControllerTests
{
    private readonly Mock<IAuthService> _authServiceMock;
    private readonly AuthController _controller;

    public AuthControllerTests()
    {
        _authServiceMock = new Mock<IAuthService>();
        _controller = new AuthController(_authServiceMock.Object);
    }

    [Fact]
    public async Task Register_ReturnsCreatedResult_WithAuthResponse()
    {
        var request = new RegisterRequestDto
        {
            FullName = "Test User",
            Email = "test@example.com",
            Password = "Password123!"
        };

        var expected = new AuthResponseDto
        {
            Token = "jwt-token",
            User = new UserProfileDto { Id = 1, FullName = "Test User", Email = "test@example.com", Role = UserRoles.User }
        };

        _authServiceMock.Setup(s => s.RegisterAsync(request)).ReturnsAsync(expected);

        var result = await _controller.Register(request);

        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        var payload = Assert.IsType<AuthResponseDto>(createdResult.Value);
        Assert.Equal("jwt-token", payload.Token);
    }

    [Fact]
    public async Task Login_ReturnsOkResult_WithAuthResponse()
    {
        var request = new LoginRequestDto { Email = "test@example.com", Password = "Password123!" };
        var expected = new AuthResponseDto
        {
            Token = "jwt-token",
            User = new UserProfileDto { Id = 1, Email = "test@example.com", Role = UserRoles.User }
        };

        _authServiceMock.Setup(s => s.LoginAsync(request)).ReturnsAsync(expected);

        var result = await _controller.Login(request);

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var payload = Assert.IsType<AuthResponseDto>(okResult.Value);
        Assert.Equal("jwt-token", payload.Token);
    }

    [Fact]
    public async Task GetProfile_ReturnsCurrentUserProfile()
    {
        SetUserClaims(5, UserRoles.User);
        var expected = new UserProfileDto { Id = 5, FullName = "Hashir", Email = "hashir@test.com", Role = UserRoles.User };
        _authServiceMock.Setup(s => s.GetProfileAsync(5)).ReturnsAsync(expected);

        var result = await _controller.GetProfile();

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var profile = Assert.IsType<UserProfileDto>(okResult.Value);
        Assert.Equal(5, profile.Id);
        Assert.Equal("Hashir", profile.FullName);
    }

    private void SetUserClaims(int userId, string role)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Role, role)
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };
    }
}
