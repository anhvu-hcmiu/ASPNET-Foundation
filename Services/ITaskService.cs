using TaskBoard.Api.Models;
using TaskBoard.Api.Requests;

namespace TaskBoard.Api.Services;

public interface ITaskService
{
    Task<PagedResult<TodoTask>> GetAllAsync(
        TaskQueryParameters query,
        CancellationToken cancellationToken = default);

    Task<TodoTask?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<TodoTask> CreateAsync(CreateTaskRequest request, CancellationToken cancellationToken = default);

    Task<TodoTask?> UpdateAsync(int id, UpdateTaskRequest request, CancellationToken cancellationToken = default);

    Task<TodoTask?> CompleteAsync(int id, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
