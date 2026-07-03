using Microsoft.EntityFrameworkCore;
using TaskBoard.Api.Data;
using TaskBoard.Api.Models;
using TaskBoard.Api.Requests;

namespace TaskBoard.Api.Services;

public class DatabaseTaskService : ITaskService
{
    private readonly AppDbContext _dbContext;

    public DatabaseTaskService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<TodoTask>> GetAllAsync(
        TaskQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        var tasksQuery = _dbContext.TodoTasks.AsNoTracking();

        if (query.IsDone is not null)
        {
            tasksQuery = tasksQuery.Where(task => task.IsDone == query.IsDone);
        }

        var search = query.GetNormalizedSearch();
        if (search is not null)
        {
            tasksQuery = tasksQuery.Where(task => task.Title.ToLower().Contains(search.ToLower()));
        }

        var totalCount = await tasksQuery.CountAsync(cancellationToken);

        tasksQuery = ApplySorting(tasksQuery, query);

        var tasks = await tasksQuery
            .Skip((query.GetPageNumber() - 1) * query.GetPageSize())
            .Take(query.GetPageSize())
            .ToListAsync(cancellationToken);

        return new PagedResult<TodoTask>(
            tasks,
            totalCount,
            query.GetPageNumber(),
            query.GetPageSize());
    }

    public async Task<TodoTask?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.TodoTasks
            .AsNoTracking()
            .FirstOrDefaultAsync(task => task.Id == id, cancellationToken);
    }

    public async Task<TodoTask> CreateAsync(CreateTaskRequest request, CancellationToken cancellationToken = default)
    {
        var task = new TodoTask
        {
            Title = request.Title.Trim(),
            IsDone = false
        };

        _dbContext.TodoTasks.Add(task);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return task;
    }

    public async Task<TodoTask?> UpdateAsync(int id, UpdateTaskRequest request, CancellationToken cancellationToken = default)
    {
        var task = await _dbContext.TodoTasks.FindAsync(new object[] { id }, cancellationToken);

        if (task is null)
        {
            return null;
        }

        task.Title = request.Title.Trim();
        task.IsDone = request.IsDone;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return task;
    }

    public async Task<TodoTask?> CompleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var task = await _dbContext.TodoTasks.FindAsync(new object[] { id }, cancellationToken);

        if (task is null)
        {
            return null;
        }

        task.IsDone = true;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return task;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var task = await _dbContext.TodoTasks.FindAsync(new object[] { id }, cancellationToken);

        if (task is null)
        {
            return false;
        }

        _dbContext.TodoTasks.Remove(task);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    private static IQueryable<TodoTask> ApplySorting(
        IQueryable<TodoTask> query,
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
