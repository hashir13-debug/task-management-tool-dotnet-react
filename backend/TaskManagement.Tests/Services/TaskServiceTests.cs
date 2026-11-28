using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Moq;
using TaskManagement.API.DTOs;
using TaskManagement.API.Hubs;
using TaskManagement.API.Models;
using TaskManagement.API.Repositories;
using TaskManagement.API.Services;
using Xunit;

namespace TaskManagement.Tests.Services;

public class TaskServiceTests
{
    private readonly Mock<ITaskRepository> _taskRepoMock;
    private readonly Mock<IUserRepository> _userRepoMock;
    private readonly Mock<IHubContext<TaskHub>> _hubContextMock;
    private readonly Mock<ILogger<TaskService>> _loggerMock;
    private readonly TaskService _taskService;

    public TaskServiceTests()
    {
        _taskRepoMock = new Mock<ITaskRepository>();
        _userRepoMock = new Mock<IUserRepository>();
        _hubContextMock = new Mock<IHubContext<TaskHub>>();
        _loggerMock = new Mock<ILogger<TaskService>>();

        var clientsMock = new Mock<IHubClients>();
        var clientProxyMock = new Mock<IClientProxy>();
        clientsMock.Setup(c => c.All).Returns(clientProxyMock.Object);
        _hubContextMock.Setup(h => h.Clients).Returns(clientsMock.Object);

        _taskService = new TaskService(
            _taskRepoMock.Object,
            _userRepoMock.Object,
            _hubContextMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task GetDashboardStatsAsync_ComputesAccurateStatusCounts()
    {
        var tasks = new List<TaskItem>
        {
            new() { Id = 1, Title = "T1", Status = TaskItemStatus.Completed, Priority = TaskPriority.Low },
            new() { Id = 2, Title = "T2", Status = TaskItemStatus.InProgress, Priority = TaskPriority.High },
            new() { Id = 3, Title = "T3", Status = TaskItemStatus.Pending, Priority = TaskPriority.Critical, DueDate = DateTime.UtcNow.AddDays(-1) },
            new() { Id = 4, Title = "T4", Status = TaskItemStatus.Pending, Priority = TaskPriority.Medium }
        };

        _taskRepoMock.Setup(r => r.GetAllAsync(1, false, null)).ReturnsAsync(tasks);

        var stats = await _taskService.GetDashboardStatsAsync(1, false);

        Assert.Equal(4, stats.TotalTasks);
        Assert.Equal(1, stats.CompletedCount);
        Assert.Equal(1, stats.InProgressCount);
        Assert.Equal(2, stats.PendingCount);
        Assert.Equal(1, stats.OverdueCount);
        Assert.Equal(2, stats.HighPriorityCount);
        Assert.False(stats.IsAdminScope);
    }

    [Fact]
    public async Task GetTaskByIdAsync_ThrowsUnauthorized_WhenRegularUserAccessesOtherUsersTask()
    {
        var task = new TaskItem { Id = 5, Title = "Private Task", CreatedById = 2, AssignedToId = 3 };
        _taskRepoMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(task);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _taskService.GetTaskByIdAsync(5, userId: 1, isAdmin: false));
    }

    [Fact]
    public async Task GetTaskByIdAsync_AllowsAdmin_ToAccessAnyTask()
    {
        var task = new TaskItem { Id = 5, Title = "Any Task", CreatedById = 2, AssignedToId = 3 };
        _taskRepoMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(task);

        var result = await _taskService.GetTaskByIdAsync(5, userId: 99, isAdmin: true);

        Assert.Equal(5, result.Id);
        Assert.Equal("Any Task", result.Title);
    }

    [Fact]
    public async Task CreateTaskAsync_SavesTaskAndReturnsDto()
    {
        var assignee = new User { Id = 2, FullName = "Hashir" };
        _userRepoMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(assignee);
        _taskRepoMock.Setup(r => r.CreateAsync(It.IsAny<TaskItem>()))
            .ReturnsAsync((TaskItem t) =>
            {
                t.Id = 100;
                t.AssignedTo = assignee;
                t.CreatedBy = new User { Id = 1, FullName = "Admin" };
                return t;
            });

        var result = await _taskService.CreateTaskAsync(new CreateTaskDto
        {
            Title = "Write Unit Tests",
            Priority = TaskPriority.High,
            Category = "Testing",
            AssignedToId = 2
        }, userId: 1, isAdmin: true);

        Assert.Equal(100, result.Id);
        Assert.Equal("Write Unit Tests", result.Title);
        Assert.Equal("Hashir", result.AssignedToName);
    }

    [Fact]
    public async Task DeleteTaskAsync_ThrowsUnauthorized_WhenNonCreatorNonAdminDeletes()
    {
        var task = new TaskItem { Id = 9, Title = "Protected", CreatedById = 1, AssignedToId = 2 };
        _taskRepoMock.Setup(r => r.GetByIdAsync(9)).ReturnsAsync(task);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _taskService.DeleteTaskAsync(9, userId: 2, isAdmin: false));
    }

    [Fact]
    public async Task ImportTasksAsync_ImportsValidAndSkipsInvalid()
    {
        _taskRepoMock.Setup(r => r.CreateAsync(It.IsAny<TaskItem>()))
            .ReturnsAsync((TaskItem t) => { t.Id = 1; return t; });

        var importList = new List<ImportTaskDto>
        {
            new() { Title = "Valid Task", Status = "Pending", Priority = "High", Category = "Backend" },
            new() { Title = "", Status = "Pending", Priority = "Low" }
        };

        var result = await _taskService.ImportTasksAsync(importList, userId: 1);

        Assert.Equal(1, result.ImportedCount);
        Assert.Equal(1, result.SkippedCount);
        Assert.Single(result.Errors);
    }
}
