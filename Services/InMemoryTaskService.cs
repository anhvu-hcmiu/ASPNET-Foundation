using TaskBoard.Api.Models;
using TaskBoard.Api.Requests;

namespace TaskBoard.Api.Services;

public class InMemoryTaskService : ITaskService
{
    private readonly List<TodoTask> _tasks =
    [
        new(1, "Learn C#", false),
        new(2, "Build first ASP.NET Core API", false)
    ];

    public Task<PagedResult<TodoTask>> GetAllAsync(
        TaskQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IEnumerable<TodoTask> tasksQuery = _tasks;

        if (query.IsDone is not null)
        {
            tasksQuery = tasksQuery.Where(task => task.IsDone == query.IsDone);
        }

        var search = query.GetNormalizedSearch();
        if (search is not null)
        {
            tasksQuery = tasksQuery.Where(task =>
                task.Title.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        tasksQuery = ApplySorting(tasksQuery, query);

        var totalCount = tasksQuery.Count();
        var tasks = tasksQuery
            .Skip((query.GetPageNumber() - 1) * query.GetPageSize())
            .Take(query.GetPageSize())
            .ToList();

        return Task.FromResult(new PagedResult<TodoTask>(
            tasks,
            totalCount,
            query.GetPageNumber(),
            query.GetPageSize()));
    }

    public Task<TodoTask?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var task = _tasks.FirstOrDefault(task => task.Id == id);

        return Task.FromResult(task);
    }

    public Task<TodoTask> CreateAsync(CreateTaskRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var nextId = _tasks.Count == 0
            ? 1
            : _tasks.Max(task => task.Id) + 1;

        var task = new TodoTask(
            nextId,
            request.Title.Trim(),
            false
        );

        _tasks.Add(task);

        return Task.FromResult(task);
    }

    public Task<TodoTask?> UpdateAsync(int id, UpdateTaskRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var taskIndex = _tasks.FindIndex(task => task.Id == id);

        if (taskIndex == -1)
        {
            return Task.FromResult<TodoTask?>(null);
        }

        var updatedTask = new TodoTask(id, request.Title.Trim(), request.IsDone);

        _tasks[taskIndex] = updatedTask;

        return Task.FromResult<TodoTask?>(updatedTask);
    }

    public Task<TodoTask?> CompleteAsync(int id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var taskIndex = _tasks.FindIndex(task => task.Id == id);

        if (taskIndex == -1)
        {
            return Task.FromResult<TodoTask?>(null);
        }

        var task = _tasks[taskIndex];
        task.IsDone = true;

        return Task.FromResult<TodoTask?>(task);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var task = await GetByIdAsync(id, cancellationToken);

        if (task is null)
        {
            return false;
        }

        _tasks.Remove(task);

        return true;
    }

    private static IEnumerable<TodoTask> ApplySorting(
        IEnumerable<TodoTask> query,
        TaskQueryParameters parameters)
    {
        return parameters.GetNormalizedSortBy() switch
        {
            "title" when parameters.IsSortDescending() => query.OrderByDescending(task => task.Title).ThenBy(task => task.Id),
            "title" => query.OrderBy(task => task.Title).ThenBy(task => task.Id),
            "isdone" when parameters.IsSortDescending() => query.OrderByDescending(task => task.IsDone).ThenBy(task => task.Id),
            "isdone" => query.OrderBy(task => task.IsDone).ThenBy(task => task.Id),
            "duedate" when parameters.IsSortDescending() => query.OrderByDescending(task => task.DueDate).ThenBy(task => task.Id),
            "duedate" => query.OrderBy(task => task.DueDate).ThenBy(task => task.Id),
            "id" when parameters.IsSortDescending() => query.OrderByDescending(task => task.Id),
            _ => query.OrderBy(task => task.Id)
        };
    }
}
