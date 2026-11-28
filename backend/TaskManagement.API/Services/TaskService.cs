using System.Text;
using Microsoft.AspNetCore.SignalR;
using TaskManagement.API.DTOs;
using TaskManagement.API.Hubs;
using TaskManagement.API.Middleware;
using TaskManagement.API.Models;
using TaskManagement.API.Repositories;

namespace TaskManagement.API.Services;

public class TaskService : ITaskService
{
    private readonly ITaskRepository _taskRepository;
    private readonly IUserRepository _userRepository;
    private readonly IHubContext<TaskHub> _hubContext;
    private readonly ILogger<TaskService> _logger;

    public TaskService(
        ITaskRepository taskRepository,
        IUserRepository userRepository,
        IHubContext<TaskHub> hubContext,
        ILogger<TaskService> logger)
    {
        _taskRepository = taskRepository;
        _userRepository = userRepository;
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task<IEnumerable<TaskResponseDto>> GetTasksAsync(int userId, bool isAdmin, TaskFilterParams? filters = null)
    {
        var tasks = await _taskRepository.GetAllAsync(userId, isAdmin, filters);
        return tasks.Select(MapToDto);
    }

    public async Task<TaskResponseDto> GetTaskByIdAsync(int taskId, int userId, bool isAdmin)
    {
        var task = await _taskRepository.GetByIdAsync(taskId);
        if (task is null)
        {
            throw new KeyNotFoundException($"Task with ID {taskId} was not found.");
        }

        if (!isAdmin && task.CreatedById != userId && task.AssignedToId != userId)
        {
            throw new UnauthorizedAccessException("You do not have permission to view this task.");
        }

        return MapToDto(task);
    }

    public async Task<TaskResponseDto> CreateTaskAsync(CreateTaskDto dto, int userId, bool isAdmin)
    {
        int? assignedToId = dto.AssignedToId ?? userId;
        if (assignedToId.HasValue)
        {
            var assignee = await _userRepository.GetByIdAsync(assignedToId.Value);
            if (assignee is null)
            {
                throw new AppException($"Assigned user with ID {assignedToId.Value} does not exist.");
            }
        }

        var task = new TaskItem
        {
            Title = dto.Title.Trim(),
            Description = dto.Description?.Trim() ?? string.Empty,
            Status = dto.Status,
            Priority = dto.Priority,
            Category = string.IsNullOrWhiteSpace(dto.Category) ? "General" : dto.Category.Trim(),
            DueDate = dto.DueDate,
            CreatedById = userId,
            AssignedToId = assignedToId,
            CreatedAt = DateTime.UtcNow
        };

        var created = await _taskRepository.CreateAsync(task);
        var response = MapToDto(created);

        _logger.LogInformation("Task {TaskId} ('{Title}') created by User {UserId}", created.Id, created.Title, userId);
        await NotifyClientsAsync("TaskCreated", response);

        return response;
    }

    public async Task<TaskResponseDto> UpdateTaskAsync(int taskId, UpdateTaskDto dto, int userId, bool isAdmin)
    {
        var existing = await _taskRepository.GetByIdAsync(taskId);
        if (existing is null)
        {
            throw new KeyNotFoundException($"Task with ID {taskId} was not found.");
        }

        if (!isAdmin && existing.CreatedById != userId && existing.AssignedToId != userId)
        {
            throw new UnauthorizedAccessException("You do not have permission to update this task.");
        }

        if (dto.AssignedToId.HasValue)
        {
            var assignee = await _userRepository.GetByIdAsync(dto.AssignedToId.Value);
            if (assignee is null)
            {
                throw new AppException($"Assigned user with ID {dto.AssignedToId.Value} does not exist.");
            }
        }

        existing.Title = dto.Title.Trim();
        existing.Description = dto.Description?.Trim() ?? string.Empty;
        existing.Status = dto.Status;
        existing.Priority = dto.Priority;
        existing.Category = string.IsNullOrWhiteSpace(dto.Category) ? "General" : dto.Category.Trim();
        existing.DueDate = dto.DueDate;
        existing.AssignedToId = dto.AssignedToId;

        var updated = await _taskRepository.UpdateAsync(existing);
        var response = MapToDto(updated);

        _logger.LogInformation("Task {TaskId} updated by User {UserId} (Status: {Status})", taskId, userId, updated.Status);
        await NotifyClientsAsync("TaskUpdated", response);

        return response;
    }

    public async Task DeleteTaskAsync(int taskId, int userId, bool isAdmin)
    {
        var existing = await _taskRepository.GetByIdAsync(taskId);
        if (existing is null)
        {
            throw new KeyNotFoundException($"Task with ID {taskId} was not found.");
        }

        if (!isAdmin && existing.CreatedById != userId)
        {
            throw new UnauthorizedAccessException("Only the task creator or an Admin can delete this task.");
        }

        await _taskRepository.DeleteAsync(taskId);
        _logger.LogInformation("Task {TaskId} deleted by User {UserId}", taskId, userId);
        await NotifyClientsAsync("TaskDeleted", new { id = taskId });
    }

    public async Task<DashboardStatsDto> GetDashboardStatsAsync(int userId, bool isAdmin)
    {
        var tasks = (await _taskRepository.GetAllAsync(userId, isAdmin)).ToList();
        var now = DateTime.UtcNow;

        return new DashboardStatsDto
        {
            TotalTasks = tasks.Count,
            PendingCount = tasks.Count(t => t.Status == TaskItemStatus.Pending),
            InProgressCount = tasks.Count(t => t.Status == TaskItemStatus.InProgress),
            CompletedCount = tasks.Count(t => t.Status == TaskItemStatus.Completed),
            OverdueCount = tasks.Count(t => t.DueDate.HasValue && t.DueDate.Value < now && t.Status != TaskItemStatus.Completed),
            HighPriorityCount = tasks.Count(t => t.Priority is TaskPriority.High or TaskPriority.Critical),
            IsAdminScope = isAdmin,
            RecentTasks = tasks
                .OrderByDescending(t => t.CreatedAt)
                .Take(5)
                .Select(MapToDto)
                .ToList()
        };
    }

    public async Task<string> ExportTasksCsvAsync(int userId, bool isAdmin)
    {
        var tasks = await _taskRepository.GetAllAsync(userId, isAdmin);
        var sb = new StringBuilder();
        sb.AppendLine("Id,Title,Description,Status,Priority,Category,DueDate,AssignedTo,CreatedBy,CreatedAt");

        foreach (var t in tasks)
        {
            sb.AppendLine(string.Join(",",
                t.Id,
                EscapeCsv(t.Title),
                EscapeCsv(t.Description),
                t.Status,
                t.Priority,
                EscapeCsv(t.Category),
                t.DueDate?.ToString("yyyy-MM-dd") ?? string.Empty,
                EscapeCsv(t.AssignedTo?.FullName ?? string.Empty),
                EscapeCsv(t.CreatedBy?.FullName ?? string.Empty),
                t.CreatedAt.ToString("yyyy-MM-ddTHH:mm:ssZ")));
        }

        _logger.LogInformation("User {UserId} exported tasks to CSV", userId);
        return sb.ToString();
    }

    public async Task<ImportResultDto> ImportTasksAsync(IEnumerable<ImportTaskDto> tasks, int userId)
    {
        var result = new ImportResultDto();
        var index = 0;

        foreach (var item in tasks)
        {
            index++;
            if (string.IsNullOrWhiteSpace(item.Title))
            {
                result.SkippedCount++;
                result.Errors.Add($"Row {index}: Title is required.");
                continue;
            }

            var status = Enum.TryParse<TaskItemStatus>(item.Status, true, out var parsedStatus)
                ? parsedStatus
                : TaskItemStatus.Pending;

            var priority = Enum.TryParse<TaskPriority>(item.Priority, true, out var parsedPriority)
                ? parsedPriority
                : TaskPriority.Medium;

            var task = new TaskItem
            {
                Title = item.Title.Trim(),
                Description = item.Description?.Trim() ?? string.Empty,
                Status = status,
                Priority = priority,
                Category = string.IsNullOrWhiteSpace(item.Category) ? "General" : item.Category.Trim(),
                DueDate = item.DueDate,
                CreatedById = userId,
                AssignedToId = userId,
                CreatedAt = DateTime.UtcNow
            };

            await _taskRepository.CreateAsync(task);
            result.ImportedCount++;
        }

        _logger.LogInformation("User {UserId} imported {Imported} tasks ({Skipped} skipped)",
            userId, result.ImportedCount, result.SkippedCount);

        if (result.ImportedCount > 0)
        {
            await NotifyClientsAsync("TasksImported", new { count = result.ImportedCount });
        }

        return result;
    }

    private async Task NotifyClientsAsync(string eventName, object payload)
    {
        try
        {
            await _hubContext.Clients.All.SendAsync(eventName, payload);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SignalR notification '{EventName}' could not be delivered", eventName);
        }
    }

    private static string EscapeCsv(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var escaped = value.Replace("\"", "\"\"");
        return $"\"{escaped}\"";
    }

    private static TaskResponseDto MapToDto(TaskItem task) => new()
    {
        Id = task.Id,
        Title = task.Title,
        Description = task.Description,
        Status = task.Status.ToString(),
        Priority = task.Priority.ToString(),
        Category = task.Category,
        DueDate = task.DueDate,
        CreatedAt = task.CreatedAt,
        UpdatedAt = task.UpdatedAt,
        CreatedById = task.CreatedById,
        CreatedByName = task.CreatedBy?.FullName ?? "Unknown",
        AssignedToId = task.AssignedToId,
        AssignedToName = task.AssignedTo?.FullName
    };
}
