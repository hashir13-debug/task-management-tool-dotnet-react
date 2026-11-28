using TaskManagement.API.DTOs;

namespace TaskManagement.API.Services;

public interface ITaskService
{
    Task<IEnumerable<TaskResponseDto>> GetTasksAsync(int userId, bool isAdmin, TaskFilterParams? filters = null);
    Task<TaskResponseDto> GetTaskByIdAsync(int taskId, int userId, bool isAdmin);
    Task<TaskResponseDto> CreateTaskAsync(CreateTaskDto dto, int userId, bool isAdmin);
    Task<TaskResponseDto> UpdateTaskAsync(int taskId, UpdateTaskDto dto, int userId, bool isAdmin);
    Task DeleteTaskAsync(int taskId, int userId, bool isAdmin);
    Task<DashboardStatsDto> GetDashboardStatsAsync(int userId, bool isAdmin);
    Task<string> ExportTasksCsvAsync(int userId, bool isAdmin);
    Task<ImportResultDto> ImportTasksAsync(IEnumerable<ImportTaskDto> tasks, int userId);
}
