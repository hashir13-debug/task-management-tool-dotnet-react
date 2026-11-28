using Microsoft.EntityFrameworkCore;
using TaskManagement.API.Data;
using TaskManagement.API.DTOs;
using TaskManagement.API.Models;
using TaskManagement.API.Repositories;
using Xunit;

namespace TaskManagement.Tests.Repositories;

public class TaskRepositoryTests
{
    private static AppDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public async Task CreateAndGetById_PersistsTaskWithRelationships()
    {
        await using var context = CreateInMemoryContext();
        var user = new User { FullName = "Hashir", Email = "hashir@test.com", PasswordHash = "hash", Role = UserRoles.User };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var repo = new TaskRepository(context);
        var created = await repo.CreateAsync(new TaskItem
        {
            Title = "Setup EF Core",
            Description = "Configure SQL Server DbContext",
            Status = TaskItemStatus.InProgress,
            Priority = TaskPriority.High,
            Category = "Database",
            CreatedById = user.Id,
            AssignedToId = user.Id
        });

        var fetched = await repo.GetByIdAsync(created.Id);

        Assert.NotNull(fetched);
        Assert.Equal("Setup EF Core", fetched!.Title);
        Assert.Equal("Hashir", fetched.CreatedBy?.FullName);
    }

    [Fact]
    public async Task GetAllAsync_FiltersByUserScopeAndSearchTerm()
    {
        await using var context = CreateInMemoryContext();
        var user1 = new User { FullName = "User One", Email = "u1@test.com", PasswordHash = "h", Role = UserRoles.User };
        var user2 = new User { FullName = "User Two", Email = "u2@test.com", PasswordHash = "h", Role = UserRoles.User };
        context.Users.AddRange(user1, user2);
        await context.SaveChangesAsync();

        context.Tasks.AddRange(
            new TaskItem { Title = "React Dashboard", Category = "Frontend", Status = TaskItemStatus.Pending, CreatedById = user1.Id, AssignedToId = user1.Id },
            new TaskItem { Title = "SQL Migration", Category = "Database", Status = TaskItemStatus.Completed, CreatedById = user2.Id, AssignedToId = user2.Id }
        );
        await context.SaveChangesAsync();

        var repo = new TaskRepository(context);

        var user1Tasks = (await repo.GetAllAsync(user1.Id, isAdmin: false)).ToList();
        var adminTasks = (await repo.GetAllAsync(user1.Id, isAdmin: true)).ToList();
        var filteredTasks = (await repo.GetAllAsync(user1.Id, isAdmin: true, new TaskFilterParams { Search = "React" })).ToList();

        Assert.Single(user1Tasks);
        Assert.Equal(2, adminTasks.Count);
        Assert.Single(filteredTasks);
        Assert.Equal("React Dashboard", filteredTasks[0].Title);
    }

    [Fact]
    public async Task DeleteAsync_RemovesTaskFromDatabase()
    {
        await using var context = CreateInMemoryContext();
        var user = new User { FullName = "Admin", Email = "a@test.com", PasswordHash = "h", Role = UserRoles.Admin };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var repo = new TaskRepository(context);
        var created = await repo.CreateAsync(new TaskItem
        {
            Title = "Temporary Task",
            CreatedById = user.Id
        });

        var deleted = await repo.DeleteAsync(created.Id);
        var afterDelete = await repo.GetByIdAsync(created.Id);

        Assert.True(deleted);
        Assert.Null(afterDelete);
    }
}
