using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using TaskBoard.Api.Data;
using TaskBoard.Api.Models;
using TaskBoard.Api.Requests;
using TaskBoard.Api.Responses;
using TaskBoard.Api.Services;

// Load .env file into environment variables before configuration is read.
// The .env file is gitignored; .env.example is committed with placeholder values.
DotNetEnv.Env.Load();

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
// Configures consistent JSON error responses and includes a trace ID for log lookup.
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
    };
});
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<ITaskService, DatabaseTaskService>();
builder.Services.AddValidation();

var app = builder.Build();

static TaskResponse ToResponse(TodoTask task) =>
    new(task.Id, task.Title, task.IsDone, task.DueDate);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    // Exposes the generated OpenAPI document in development for API discovery and tooling.
    // http://localhost:5056/openapi/v1.json
    app.MapOpenApi();
    // Exposes a visual API reference UI that reads the OpenAPI document.
    // http://localhost:5056/scalar/v1
    app.MapScalarApiReference();
}

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler();
}
// Adds a ProblemDetails response body for error status codes that would otherwise be empty.
app.UseStatusCodePages();

app.UseHttpsRedirection();

app.MapGet("/tasks", async (
    [AsParameters] TaskQueryParameters query,
    ITaskService taskService,
    CancellationToken cancellationToken) =>
{
    var validationErrors = query.Validate();
    if (validationErrors.Count > 0)
    {
        return Results.ValidationProblem(validationErrors);
    }

    var tasks = await taskService.GetAllAsync(query, cancellationToken);
    var response = new PagedResponse<TaskResponse>(
        tasks.Items.Select(ToResponse).ToList(),
        tasks.TotalCount,
        tasks.PageNumber,
        tasks.PageSize);

    return Results.Ok(response);
})
.Produces<PagedResponse<TaskResponse>>(StatusCodes.Status200OK)
.ProducesValidationProblem();

app.MapGet("/tasks/{id:int}", async (int id, ITaskService taskService, CancellationToken cancellationToken) =>
{
    var task = await taskService.GetByIdAsync(id, cancellationToken);

    return task is null
        ? Results.NotFound()
        : Results.Ok(ToResponse(task));
})
.WithName("GetTaskById")
.Produces<TaskResponse>(StatusCodes.Status200OK)
.ProducesProblem(StatusCodes.Status404NotFound);

app.MapPost("/tasks", async (CreateTaskRequest request, ITaskService taskService, CancellationToken cancellationToken) =>
{
    var task = await taskService.CreateAsync(request, cancellationToken);

    Console.WriteLine($"Task created: {task.Id} - {task.Title}");

    return Results.Created($"/tasks/{task.Id}", ToResponse(task));
})
.Produces<TaskResponse>(StatusCodes.Status201Created)
.ProducesValidationProblem();

app.MapPut("/tasks/{id:int}", async (int id, UpdateTaskRequest request, ITaskService taskService, CancellationToken cancellationToken) =>
{
    var updatedTask = await taskService.UpdateAsync(id, request, cancellationToken);

    return updatedTask is null
        ? Results.NotFound()
        : Results.Ok(ToResponse(updatedTask));
})
.Produces<TaskResponse>(StatusCodes.Status200OK)
.ProducesValidationProblem()
.ProducesProblem(StatusCodes.Status404NotFound);

app.MapPatch("/tasks/{id:int}/complete", async (int id, ITaskService taskService, CancellationToken cancellationToken) =>
{
    var updatedTask = await taskService.CompleteAsync(id, cancellationToken);

    return updatedTask is null
        ? Results.NotFound()
        : Results.Ok(ToResponse(updatedTask));
})
.Produces<TaskResponse>(StatusCodes.Status200OK)
.ProducesProblem(StatusCodes.Status404NotFound);

app.MapDelete("/tasks/{id:int}", async (int id, ITaskService taskService, CancellationToken cancellationToken) =>
{
    var deleted = await taskService.DeleteAsync(id, cancellationToken);

    return deleted
        ? Results.NoContent()
        : Results.NotFound();
})
.Produces(StatusCodes.Status204NoContent)
.ProducesProblem(StatusCodes.Status404NotFound);

app.Run();

public partial class Program;
