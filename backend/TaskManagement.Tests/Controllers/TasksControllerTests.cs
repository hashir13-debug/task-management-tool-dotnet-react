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

public class TasksControllerTests
{
    private readonly Mock<ITaskService> _taskServiceMock;
    private readonly TasksController _controller;

    public TasksControllerTests()
    {
        _taskServiceMock = new Mock<ITaskService>();
        _controller = new TasksController(_taskServiceMock.Object);
        SetUserContext(1, UserRoles.User);
    }

    [Fact]
    public async Task GetTasks_ReturnsOkWithTaskList()
    {
        var expected = new List<TaskResponseDto>
        {
            new() { Id = 1, Title = "Build API", Status = "InProgress", Priority = "High" }
        };
        _taskServiceMock.Setup(s => s.GetTasksAsync(1, false, It.IsAny<TaskFilterParams>()))
            .ReturnsAsync(expected);

        var result = await _controller.GetTasks(new TaskFilterParams());

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var tasks = Assert.IsAssignableFrom<IEnumerable<TaskResponseDto>>(okResult.Value);
        Assert.Single(tasks);
    }

    [Fact]
    public async Task GetDashboardStats_PassesAdminFlagCorrectly()
    {
        SetUserContext(99, UserRoles.Admin);
        var expected = new DashboardStatsDto
        {
            TotalTasks = 10,
            CompletedCount = 4,
            InProgressCount = 3,
            PendingCount = 3,
            IsAdminScope = true
        };
        _taskServiceMock.Setup(s => s.GetDashboardStatsAsync(99, true)).ReturnsAsync(expected);

        var result = await _controller.GetDashboardStats();

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var stats = Assert.IsType<DashboardStatsDto>(okResult.Value);
        Assert.True(stats.IsAdminScope);
        Assert.Equal(10, stats.TotalTasks);
    }

    [Fact]
    public async Task CreateTask_ReturnsCreatedAtAction()
    {
        var dto = new CreateTaskDto { Title = "New Task", Priority = TaskPriority.High };
        var created = new TaskResponseDto { Id = 42, Title = "New Task", Priority = "High" };

        _taskServiceMock.Setup(s => s.CreateTaskAsync(dto, 1, false)).ReturnsAsync(created);

        var result = await _controller.CreateTask(dto);

        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(42, ((TaskResponseDto)createdResult.Value!).Id);
    }

    [Fact]
    public async Task DeleteTask_ReturnsNoContent()
    {
        _taskServiceMock.Setup(s => s.DeleteTaskAsync(7, 1, false)).Returns(Task.CompletedTask);

        var result = await _controller.DeleteTask(7);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task ExportCsv_ReturnsFileContentResult()
    {
        _taskServiceMock.Setup(s => s.ExportTasksCsvAsync(1, false))
            .ReturnsAsync("Id,Title\n1,\"Demo\"");

        var result = await _controller.ExportCsv();

        var fileResult = Assert.IsType<FileContentResult>(result);
        Assert.Equal("text/csv", fileResult.ContentType);
    }

    private void SetUserContext(int userId, string role)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Role, role)
        };
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"))
            }
        };
    }
}
