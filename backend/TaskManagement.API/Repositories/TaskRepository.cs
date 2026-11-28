using Microsoft.EntityFrameworkCore;
using TaskManagement.API.Data;
using TaskManagement.API.DTOs;
using TaskManagement.API.Models;

namespace TaskManagement.API.Repositories;

public class TaskRepository : ITaskRepository
{
    private readonly AppDbContext _context;

    public TaskRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<TaskItem>> GetAllAsync(int? userId, bool isAdmin, TaskFilterParams? filters = null)
    {
        IQueryable<TaskItem> query = _context.Tasks
            .AsNoTracking()
            .Include(t => t.CreatedBy)
            .Include(t => t.AssignedTo);

        if (!isAdmin && userId.HasValue)
        {
            query = query.Where(t => t.CreatedById == userId.Value || t.AssignedToId == userId.Value);
        }

        if (filters is not null)
        {
            if (!string.IsNullOrWhiteSpace(filters.Search))
            {
                var term = filters.Search.Trim().ToLower();
                query = query.Where(t =>
                    t.Title.ToLower().Contains(term) ||
                    t.Description.ToLower().Contains(term) ||
                    t.Category.ToLower().Contains(term));
            }

            if (filters.Status.HasValue)
            {
                query = query.Where(t => t.Status == filters.Status.Value);
            }

            if (filters.Priority.HasValue)
            {
                query = query.Where(t => t.Priority == filters.Priority.Value);
            }

            if (!string.IsNullOrWhiteSpace(filters.Category))
            {
                var cat = filters.Category.Trim().ToLower();
                query = query.Where(t => t.Category.ToLower() == cat);
            }

            query = (filters.SortBy?.ToLowerInvariant(), filters.SortDescending) switch
            {
                ("title", false) => query.OrderBy(t => t.Title),
                ("title", true) => query.OrderByDescending(t => t.Title),
                ("priority", false) => query.OrderBy(t => t.Priority),
                ("priority", true) => query.OrderByDescending(t => t.Priority),
                ("createdat", false) => query.OrderBy(t => t.CreatedAt),
                ("createdat", true) => query.OrderByDescending(t => t.CreatedAt),
                ("duedate", true) => query.OrderByDescending(t => t.DueDate),
                _ => query.OrderBy(t => t.DueDate ?? DateTime.MaxValue).ThenByDescending(t => t.CreatedAt)
            };
        }
        else
        {
            query = query.OrderByDescending(t => t.CreatedAt);
        }

        return await query.ToListAsync();
    }

    public async Task<TaskItem?> GetByIdAsync(int id)
    {
        return await _context.Tasks
            .Include(t => t.CreatedBy)
            .Include(t => t.AssignedTo)
            .FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<TaskItem> CreateAsync(TaskItem task)
    {
        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        return (await GetByIdAsync(task.Id))!;
    }

    public async Task<TaskItem> UpdateAsync(TaskItem task)
    {
        task.UpdatedAt = DateTime.UtcNow;
        _context.Tasks.Update(task);
        await _context.SaveChangesAsync();

        return (await GetByIdAsync(task.Id))!;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var task = await _context.Tasks.FindAsync(id);
        if (task is null)
        {
            return false;
        }

        _context.Tasks.Remove(task);
        await _context.SaveChangesAsync();
        return true;
    }
}
