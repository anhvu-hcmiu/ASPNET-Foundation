using Microsoft.AspNetCore.Mvc;
using TaskBoard.Api.Models;
using TaskBoard.Api.Requests;
using TaskBoard.Api.Responses;
using TaskBoard.Api.Services;

namespace TaskBoard.Api.Endpoints;

public static class TaskEndpoints
{
    public static RouteGroupBuilder MapTaskEndpoints(this WebApplication app)
    {
        var tasks = app.MapGroup("/tasks")
            .WithTags("Tasks");

        tasks.MapGet("", async (
            [AsParameters] TaskQueryParameters query,
            ITaskService taskService,
            CancellationToken cancellationToken) =>
        {
            var validationErrors = query.Validate();
            if (validationErrors.Count > 0)
            {
                return Results.ValidationProblem(validationErrors);
            }

            var pagedTasks = await taskService.GetAllAsync(query, cancellationToken);
            var response = new PagedResponse<TaskResponse>(
                pagedTasks.Items.Select(ToResponse).ToList(),
                pagedTasks.TotalCount,
                pagedTasks.PageNumber,
                pagedTasks.PageSize);

            return Results.Ok(response);
        })
        .Produces<PagedResponse<TaskResponse>>(StatusCodes.Status200OK)
        .ProducesValidationProblem();

        tasks.MapGet("/{id:int}", async (int id, ITaskService taskService, CancellationToken cancellationToken) =>
        {
            var task = await taskService.GetByIdAsync(id, cancellationToken);

            return task is null
                ? Results.NotFound()
                : Results.Ok(ToResponse(task));
        })
        .WithName("GetTaskById")
        .Produces<TaskResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound);

        tasks.MapPost("", async (CreateTaskRequest request, ITaskService taskService, CancellationToken cancellationToken) =>
        {
            var task = await taskService.CreateAsync(request, cancellationToken);

            Console.WriteLine($"Task created: {task.Id} - {task.Title}");

            return Results.Created($"/tasks/{task.Id}", ToResponse(task));
        })
        .Produces<TaskResponse>(StatusCodes.Status201Created)
        .ProducesValidationProblem();

        tasks.MapPut("/{id:int}", async (int id, UpdateTaskRequest request, ITaskService taskService, CancellationToken cancellationToken) =>
        {
            var updatedTask = await taskService.UpdateAsync(id, request, cancellationToken);

            return updatedTask is null
                ? Results.NotFound()
                : Results.Ok(ToResponse(updatedTask));
        })
        .Produces<TaskResponse>(StatusCodes.Status200OK)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status404NotFound);

        tasks.MapPatch("/{id:int}/complete", async (int id, ITaskService taskService, CancellationToken cancellationToken) =>
        {
            var updatedTask = await taskService.CompleteAsync(id, cancellationToken);

            return updatedTask is null
                ? Results.NotFound()
                : Results.Ok(ToResponse(updatedTask));
        })
        .Produces<TaskResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound);

        tasks.MapDelete("/{id:int}", async (int id, ITaskService taskService, CancellationToken cancellationToken) =>
        {
            var deleted = await taskService.DeleteAsync(id, cancellationToken);

            return deleted
                ? Results.NoContent()
                : Results.NotFound();
        })
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status404NotFound);

        return tasks;
    }

    private static TaskResponse ToResponse(TodoTask task) =>
        new(task.Id, task.Title, task.IsDone, task.DueDate);
}
