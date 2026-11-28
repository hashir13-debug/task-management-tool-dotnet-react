using Microsoft.EntityFrameworkCore;
using TaskManagement.API.Models;

namespace TaskManagement.API.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(AppDbContext context, ILogger logger)
    {
        if (await context.Users.AnyAsync())
        {
            return;
        }

        logger.LogInformation("Seeding initial users and sample tasks...");

        var adminUser = new User
        {
            FullName = "Admin User",
            Email = "admin@taskflow.io",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
            Role = UserRoles.Admin,
            CreatedAt = DateTime.UtcNow
        };

        var regularUser = new User
        {
            FullName = "Muhammad Hashir",
            Email = "user@taskflow.io",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("User@123"),
            Role = UserRoles.User,
            CreatedAt = DateTime.UtcNow
        };

        context.Users.AddRange(adminUser, regularUser);
        await context.SaveChangesAsync();

        var sampleTasks = new List<TaskItem>
        {
            new()
            {
                Title = "Design SQL Server Database Schema",
                Description = "Finalize Users and Tasks entity relationships with EF Core migrations and proper indexes.",
                Status = TaskItemStatus.Completed,
                Priority = TaskPriority.High,
                Category = "Database",
                DueDate = DateTime.UtcNow.AddDays(-2),
                CreatedById = adminUser.Id,
                AssignedToId = regularUser.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-5)
            },
            new()
            {
                Title = "Implement JWT Authentication & RBAC",
                Description = "Add secure registration, login, and role-based access control for Admin and regular users.",
                Status = TaskItemStatus.InProgress,
                Priority = TaskPriority.Critical,
                Category = "Security",
                DueDate = DateTime.UtcNow.AddDays(3),
                CreatedById = adminUser.Id,
                AssignedToId = regularUser.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-3)
            },
            new()
            {
                Title = "Configure SonarQube Code Quality Gate",
                Description = "Set up SonarQube analysis rules for both ASP.NET Core C# backend and React.js frontend.",
                Status = TaskItemStatus.Pending,
                Priority = TaskPriority.Medium,
                Category = "DevOps",
                DueDate = DateTime.UtcNow.AddDays(7),
                CreatedById = regularUser.Id,
                AssignedToId = regularUser.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            },
            new()
            {
                Title = "Review Sprint 1 Unit Test Coverage",
                Description = "Verify xUnit test coverage across controllers, services, and repository data access layers.",
                Status = TaskItemStatus.Pending,
                Priority = TaskPriority.High,
                Category = "Testing",
                DueDate = DateTime.UtcNow.AddDays(5),
                CreatedById = adminUser.Id,
                AssignedToId = adminUser.Id,
                CreatedAt = DateTime.UtcNow
            }
        };

        context.Tasks.AddRange(sampleTasks);
        await context.SaveChangesAsync();
        logger.LogInformation("Database seeding completed with {UserCount} users and {TaskCount} tasks.", 2, sampleTasks.Count);
    }
}
