using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TaskBoard.Api.Data;
using TaskBoard.Api.Requests;
using TaskBoard.Api.Responses;

namespace TaskBoard.Api.Tests;

public class TasksApiTests
{
    [Fact]
    public async Task OpenApi_contract_documents_task_status_codes()
    {
        await using var factory = new TasksApiFactory();
        var client = factory.CreateClient();

        using var document = await JsonDocument.ParseAsync(
            await client.GetStreamAsync("/openapi/v1.json"));

        var paths = document.RootElement.GetProperty("paths");

        AssertResponse(paths, "/tasks", "get", "200");
        AssertResponse(paths, "/tasks", "get", "400");
        AssertResponse(paths, "/tasks", "post", "201");
        AssertResponse(paths, "/tasks", "post", "400");
        AssertResponse(paths, "/tasks/{id}", "get", "200");
        AssertResponse(paths, "/tasks/{id}", "get", "404");
        AssertResponse(paths, "/tasks/{id}", "put", "200");
        AssertResponse(paths, "/tasks/{id}", "put", "400");
        AssertResponse(paths, "/tasks/{id}", "put", "404");
        AssertResponse(paths, "/tasks/{id}/complete", "patch", "200");
        AssertResponse(paths, "/tasks/{id}/complete", "patch", "404");
        AssertResponse(paths, "/tasks/{id}", "delete", "204");
        AssertResponse(paths, "/tasks/{id}", "delete", "404");
    }

    [Fact]
    public async Task Get_tasks_returns_ok_with_task_responses()
    {
        await using var factory = new TasksApiFactory();
        var client = factory.CreateClient();
        var created = await CreateTaskAsync(client, "Read HTTP status codes");

        var response = await client.GetAsync("/tasks");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<PagedResponse<TaskResponse>>();
        Assert.NotNull(result);
        var task = Assert.Single(result.Items);
        Assert.Equal(created.Id, task.Id);
        Assert.Equal("Read HTTP status codes", task.Title);
        Assert.False(task.IsDone);
        Assert.Equal(1, result.TotalCount);
        Assert.Equal(1, result.PageNumber);
        Assert.Equal(10, result.PageSize);
        Assert.Equal(1, result.TotalPages);
    }

    [Fact]
    public async Task Get_tasks_applies_pagination_filtering_and_sorting()
    {
        await using var factory = new TasksApiFactory();
        var client = factory.CreateClient();
        await CreateTaskAsync(client, "Write API notes");
        await CreateTaskAsync(client, "Review EF query");
        await CreateTaskAsync(client, "Test API pagination");
        var completed = await CreateTaskAsync(client, "Archive API draft");
        await client.PatchAsync($"/tasks/{completed.Id}/complete", null);

        var response = await client.GetAsync(
            "/tasks?pageNumber=2&pageSize=1&isDone=false&search=api&sortBy=title&sortDirection=asc");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<PagedResponse<TaskResponse>>();
        Assert.NotNull(result);
        var task = Assert.Single(result.Items);
        Assert.Equal("Write API notes", task.Title);
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.PageNumber);
        Assert.Equal(1, result.PageSize);
        Assert.Equal(2, result.TotalPages);
    }

    [Fact]
    public async Task Get_tasks_returns_bad_request_for_invalid_query()
    {
        await using var factory = new TasksApiFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/tasks?pageNumber=0&pageSize=100&sortBy=unknown");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Get_task_by_id_returns_ok_when_task_exists()
    {
        await using var factory = new TasksApiFactory();
        var client = factory.CreateClient();
        var created = await CreateTaskAsync(client, "Fetch one task");

        var response = await client.GetAsync($"/tasks/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var task = await response.Content.ReadFromJsonAsync<TaskResponse>();
        Assert.Equal(created.Id, task!.Id);
        Assert.Equal("Fetch one task", task.Title);
    }

    [Fact]
    public async Task Get_task_by_id_returns_not_found_when_task_is_missing()
    {
        await using var factory = new TasksApiFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/tasks/404");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Post_task_returns_created_task_and_location_header()
    {
        await using var factory = new TasksApiFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/tasks",
            new CreateTaskRequest("  New API task  "));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var task = await response.Content.ReadFromJsonAsync<TaskResponse>();
        Assert.NotNull(task);
        Assert.Equal("New API task", task.Title);
        Assert.False(task.IsDone);
        Assert.Equal($"/tasks/{task.Id}", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Post_task_returns_bad_request_when_title_is_missing()
    {
        await using var factory = new TasksApiFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/tasks", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Put_task_returns_ok_when_task_exists()
    {
        await using var factory = new TasksApiFactory();
        var client = factory.CreateClient();
        var created = await CreateTaskAsync(client, "Before update");

        var response = await client.PutAsJsonAsync(
            $"/tasks/{created.Id}",
            new UpdateTaskRequest("  After update  ", true));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var task = await response.Content.ReadFromJsonAsync<TaskResponse>();
        Assert.Equal(created.Id, task!.Id);
        Assert.Equal("After update", task.Title);
        Assert.True(task.IsDone);
    }

    [Fact]
    public async Task Put_task_returns_not_found_when_task_is_missing()
    {
        await using var factory = new TasksApiFactory();
        var client = factory.CreateClient();

        var response = await client.PutAsJsonAsync(
            "/tasks/404",
            new UpdateTaskRequest("Missing", true));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Put_task_returns_bad_request_when_title_is_missing()
    {
        await using var factory = new TasksApiFactory();
        var client = factory.CreateClient();
        var created = await CreateTaskAsync(client, "Before invalid update");

        var response = await client.PutAsJsonAsync($"/tasks/{created.Id}", new { isDone = true });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patch_complete_returns_ok_when_task_exists()
    {
        await using var factory = new TasksApiFactory();
        var client = factory.CreateClient();
        var created = await CreateTaskAsync(client, "Complete by API");

        var response = await client.PatchAsync($"/tasks/{created.Id}/complete", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var task = await response.Content.ReadFromJsonAsync<TaskResponse>();
        Assert.True(task!.IsDone);
    }

    [Fact]
    public async Task Patch_complete_returns_not_found_when_task_is_missing()
    {
        await using var factory = new TasksApiFactory();
        var client = factory.CreateClient();

        var response = await client.PatchAsync("/tasks/404/complete", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_task_returns_no_content_when_task_exists()
    {
        await using var factory = new TasksApiFactory();
        var client = factory.CreateClient();
        var created = await CreateTaskAsync(client, "Delete by API");

        var response = await client.DeleteAsync($"/tasks/{created.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(0, response.Content.Headers.ContentLength);
    }

    [Fact]
    public async Task Delete_task_returns_not_found_when_task_is_missing()
    {
        await using var factory = new TasksApiFactory();
        var client = factory.CreateClient();

        var response = await client.DeleteAsync("/tasks/404");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static async Task<TaskResponse> CreateTaskAsync(HttpClient client, string title)
    {
        var response = await client.PostAsJsonAsync("/tasks", new CreateTaskRequest(title));
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<TaskResponse>())!;
    }

    private static void AssertResponse(
        JsonElement paths,
        string path,
        string method,
        string statusCode)
    {
        Assert.True(paths.TryGetProperty(path, out var pathItem), $"Missing OpenAPI path '{path}'.");
        Assert.True(pathItem.TryGetProperty(method, out var operation), $"Missing {method.ToUpperInvariant()} {path}.");

        var responses = operation.GetProperty("responses");
        Assert.True(
            responses.TryGetProperty(statusCode, out _),
            $"Missing {statusCode} response for {method.ToUpperInvariant()} {path}.");
    }

    private sealed class TasksApiFactory : WebApplicationFactory<Program>
    {
        private readonly SqliteConnection _connection = new("Filename=:memory:");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            _connection.Open();

            builder.UseEnvironment("Development");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<AppDbContext>();
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.RemoveAll<DbConnection>();

                services.AddSingleton<DbConnection>(_connection);
                services.AddDbContext<AppDbContext>((serviceProvider, options) =>
                {
                    var connection = serviceProvider.GetRequiredService<DbConnection>();
                    options.UseSqlite(connection);
                });

                using var scope = services.BuildServiceProvider().CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                dbContext.Database.EnsureCreated();
            });
        }

        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }
}
