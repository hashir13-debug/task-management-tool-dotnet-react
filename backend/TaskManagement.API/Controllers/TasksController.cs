using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.API.DTOs;
using TaskManagement.API.Models;
using TaskManagement.API.Services;

namespace TaskManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TasksController : ControllerBase
{
    private readonly ITaskService _taskService;

    public TasksController(ITaskService taskService)
    {
        _taskService = taskService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<TaskResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<TaskResponseDto>>> GetTasks([FromQuery] TaskFilterParams filters)
    {
        var (userId, isAdmin) = GetUserContext();
        var tasks = await _taskService.GetTasksAsync(userId, isAdmin, filters);
        return Ok(tasks);
    }

    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(DashboardStatsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardStatsDto>> GetDashboardStats()
    {
        var (userId, isAdmin) = GetUserContext();
        var stats = await _taskService.GetDashboardStatsAsync(userId, isAdmin);
        return Ok(stats);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(TaskResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskResponseDto>> GetTaskById(int id)
    {
        var (userId, isAdmin) = GetUserContext();
        var task = await _taskService.GetTaskByIdAsync(id, userId, isAdmin);
        return Ok(task);
    }

    [HttpPost]
    [ProducesResponseType(typeof(TaskResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TaskResponseDto>> CreateTask([FromBody] CreateTaskDto dto)
    {
        var (userId, isAdmin) = GetUserContext();
        var created = await _taskService.CreateTaskAsync(dto, userId, isAdmin);
        return CreatedAtAction(nameof(GetTaskById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(TaskResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskResponseDto>> UpdateTask(int id, [FromBody] UpdateTaskDto dto)
    {
        var (userId, isAdmin) = GetUserContext();
        var updated = await _taskService.UpdateTaskAsync(id, dto, userId, isAdmin);
        return Ok(updated);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteTask(int id)
    {
        var (userId, isAdmin) = GetUserContext();
        await _taskService.DeleteTaskAsync(id, userId, isAdmin);
        return NoContent();
    }

    [HttpGet("export/csv")]
    public async Task<IActionResult> ExportCsv()
    {
        var (userId, isAdmin) = GetUserContext();
        var csv = await _taskService.ExportTasksCsvAsync(userId, isAdmin);
        var bytes = Encoding.UTF8.GetBytes(csv);
        return File(bytes, "text/csv", $"tasks-export-{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
    }

    [HttpGet("export/json")]
    public async Task<ActionResult<IEnumerable<TaskResponseDto>>> ExportJson()
    {
        var (userId, isAdmin) = GetUserContext();
        var tasks = await _taskService.GetTasksAsync(userId, isAdmin);
        return Ok(tasks);
    }

    [HttpPost("import")]
    [ProducesResponseType(typeof(ImportResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ImportResultDto>> ImportTasks([FromBody] List<ImportTaskDto> tasks)
    {
        var (userId, _) = GetUserContext();
        var result = await _taskService.ImportTasksAsync(tasks, userId);
        return Ok(result);
    }

    private (int UserId, bool IsAdmin) GetUserContext()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(claim, out var userId))
        {
            throw new UnauthorizedAccessException("Invalid user token.");
        }

        var isAdmin = User.IsInRole(UserRoles.Admin);
        return (userId, isAdmin);
    }
}
