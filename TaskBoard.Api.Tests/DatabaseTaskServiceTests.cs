using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Api.Data;
using TaskBoard.Api.Models;
using TaskBoard.Api.Requests;
using TaskBoard.Api.Services;

namespace TaskBoard.Api.Tests;

public class DatabaseTaskServiceTests
{
    [Fact]
    public async Task CreateAsync_creates_incomplete_task_with_trimmed_title()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = new DatabaseTaskService(database.Context);

        var task = await service.CreateAsync(new CreateTaskRequest("  Learn tests  "));

        Assert.True(task.Id > 0);
        Assert.Equal("Learn tests", task.Title);
        Assert.False(task.IsDone);
    }

    [Fact]
    public async Task GetAllAsync_returns_tasks_ordered_by_id()
    {
        await using var database = await TestDatabase.CreateAsync();
        database.Context.TodoTasks.AddRange(
            new TodoTask { Id = 20, Title = "Second" },
            new TodoTask { Id = 10, Title = "First" });
        await database.Context.SaveChangesAsync();

        var service = new DatabaseTaskService(database.Context);

        var result = await service.GetAllAsync(new TaskQueryParameters());

        Assert.Collection(
            result.Items,
            task => Assert.Equal(10, task.Id),
            task => Assert.Equal(20, task.Id));
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(1, result.PageNumber);
        Assert.Equal(10, result.PageSize);
    }

    [Fact]
    public async Task GetAllAsync_filters_sorts_and_pages_tasks()
    {
        await using var database = await TestDatabase.CreateAsync();
        database.Context.TodoTasks.AddRange(
            new TodoTask { Id = 1, Title = "Write API notes", IsDone = false, DueDate = new DateTime(2026, 7, 3) },
            new TodoTask { Id = 2, Title = "Review EF query", IsDone = false, DueDate = new DateTime(2026, 7, 1) },
            new TodoTask { Id = 3, Title = "Archive API draft", IsDone = true, DueDate = new DateTime(2026, 7, 2) },
            new TodoTask { Id = 4, Title = "Test API pagination", IsDone = false, DueDate = new DateTime(2026, 7, 4) });
        await database.Context.SaveChangesAsync();

        var service = new DatabaseTaskService(database.Context);

        var result = await service.GetAllAsync(new TaskQueryParameters
        {
            PageNumber = 2,
            PageSize = 1,
            IsDone = false,
            Search = "api",
            SortBy = "dueDate",
            SortDirection = "desc"
        });

        var task = Assert.Single(result.Items);
        Assert.Equal(1, task.Id);
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.PageNumber);
        Assert.Equal(1, result.PageSize);
    }

    [Fact]
    public async Task GetByIdAsync_returns_task_when_it_exists()
    {
        await using var database = await TestDatabase.CreateAsync();
        database.Context.TodoTasks.Add(new TodoTask { Id = 7, Title = "Existing" });
        await database.Context.SaveChangesAsync();

        var service = new DatabaseTaskService(database.Context);

        var task = await service.GetByIdAsync(7);

        Assert.NotNull(task);
        Assert.Equal("Existing", task.Title);
    }

    [Fact]
    public async Task GetByIdAsync_returns_null_when_task_is_missing()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = new DatabaseTaskService(database.Context);

        var task = await service.GetByIdAsync(404);

        Assert.Null(task);
    }

    [Fact]
    public async Task UpdateAsync_updates_existing_task()
    {
        await using var database = await TestDatabase.CreateAsync();
        database.Context.TodoTasks.Add(new TodoTask { Id = 3, Title = "Old", IsDone = false });
        await database.Context.SaveChangesAsync();

        var service = new DatabaseTaskService(database.Context);

        var task = await service.UpdateAsync(3, new UpdateTaskRequest("  New  ", true));

        Assert.NotNull(task);
        Assert.Equal("New", task.Title);
        Assert.True(task.IsDone);
    }

    [Fact]
    public async Task UpdateAsync_returns_null_when_task_is_missing()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = new DatabaseTaskService(database.Context);

        var task = await service.UpdateAsync(404, new UpdateTaskRequest("Missing", true));

        Assert.Null(task);
    }

    [Fact]
    public async Task CompleteAsync_marks_existing_task_as_done()
    {
        await using var database = await TestDatabase.CreateAsync();
        database.Context.TodoTasks.Add(new TodoTask { Id = 5, Title = "Finish", IsDone = false });
        await database.Context.SaveChangesAsync();

        var service = new DatabaseTaskService(database.Context);

        var task = await service.CompleteAsync(5);

        Assert.NotNull(task);
        Assert.True(task.IsDone);
    }

    [Fact]
    public async Task CompleteAsync_returns_null_when_task_is_missing()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = new DatabaseTaskService(database.Context);

        var task = await service.CompleteAsync(404);

        Assert.Null(task);
    }

    [Fact]
    public async Task DeleteAsync_removes_existing_task()
    {
        await using var database = await TestDatabase.CreateAsync();
        database.Context.TodoTasks.Add(new TodoTask { Id = 8, Title = "Remove" });
        await database.Context.SaveChangesAsync();

        var service = new DatabaseTaskService(database.Context);

        var deleted = await service.DeleteAsync(8);

        Assert.True(deleted);
        Assert.Null(await database.Context.TodoTasks.FindAsync(8));
    }

    [Fact]
    public async Task DeleteAsync_returns_false_when_task_is_missing()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = new DatabaseTaskService(database.Context);

        var deleted = await service.DeleteAsync(404);

        Assert.False(deleted);
    }

    private sealed class TestDatabase : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;

        private TestDatabase(SqliteConnection connection, AppDbContext context)
        {
            _connection = connection;
            Context = context;
        }

        public AppDbContext Context { get; }

        public static async Task<TestDatabase> CreateAsync()
        {
            var connection = new SqliteConnection("Filename=:memory:");
            await connection.OpenAsync();

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connection)
                .Options;

            var context = new AppDbContext(options);
            await context.Database.EnsureCreatedAsync();

            return new TestDatabase(connection, context);
        }

        public async ValueTask DisposeAsync()
        {
            await Context.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }
}
