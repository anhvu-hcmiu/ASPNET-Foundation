# TaskBoard API Learning Path

This document tracks what has already been learned in this project and what should come next.

## Project Goal

Build a small ASP.NET Core Todo API while learning real backend concepts step by step:

- Minimal APIs
- Models, request DTOs, and response DTOs
- Services and dependency injection
- Validation and consistent error responses
- Entity Framework Core
- PostgreSQL persistence
- Async code
- Migrations
- Service tests and HTTP integration tests
- Background jobs
- Message queues
- Change Data Capture (CDC) later, after outbox and queues
- Cron jobs / scheduled jobs
- Observability: logs, health checks, metrics, traces, dashboards, and alerts
- Resilience: timeouts, retries, and graceful shutdown
- Distributed workflow coordination with sagas later
- Secure configuration and secret handling
- Deployment, rollback, and operational checks
- Production-readiness basics

## Production Learning Goal

This learning path is not meant to treat TaskBoard as a toy app. The app is intentionally small so the production concepts are easier to see.

Every topic should answer at least one real production question:

- What failure or bug does this prevent?
- How would this behave under concurrent users?
- How would this behave if the database, network, queue, or worker is slow or unavailable?
- How would we know it broke in production?
- How would we deploy, roll back, or recover it safely?

Key idea: the project is small, but the concepts should be the same ones used in real backend systems.

## Current Project Shape

The project is now split into a few clear areas:

```text
Data/
  AppDbContext.cs

Models/
  TodoTask.cs

Requests/
  CreateTaskRequest.cs
  UpdateTaskRequest.cs

Responses/
  TaskResponse.cs

Services/
  ITaskService.cs
  InMemoryTaskService.cs
  DatabaseTaskService.cs

Migrations/
  InitialCreate
  AddDueDateToTodoTask
  AddTodoTaskConstraints

TaskBoard.Api.Tests/
  DatabaseTaskServiceTests.cs
  TasksApiTests.cs

Program.cs
```

## Current Status

The API already has PostgreSQL persistence, validation, ProblemDetails-based error handling, service-level tests, response DTOs, explicit OpenAPI response metadata, HTTP integration tests, EF Core mapping constraints, indexes, `.env`-based configuration, `CancellationToken` support, and bounded/queryable list endpoints.

The route groups and endpoint organization target is complete. The next best learning target is **users and EF Core relationships**. After that, move into querying related data, authentication, and ownership-based authorization.

## Already Learned

### Minimal API Endpoints

You have endpoints for the basic Todo operations:

- `GET /tasks`
- `GET /tasks/{id}`
- `POST /tasks`
- `PUT /tasks/{id}`
- `PATCH /tasks/{id}/complete`
- `DELETE /tasks/{id}`

Key idea: `Program.cs` maps HTTP requests to small handler functions.

### Models

`TodoTask` represents the main data in the app:

```csharp
public class TodoTask
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool IsDone { get; set; }
    public DateTime? DueDate { get; set; }
}
```

Key idea: this is the entity that EF Core maps to a database table.

### Request DTOs

The API uses separate request types:

- `CreateTaskRequest`
- `UpdateTaskRequest`

Key idea: request DTOs describe what the client sends. They should not always be the same as database entities.

### Service Layer

The API uses `ITaskService` instead of putting all logic directly in `Program.cs`.

Key idea: endpoints should handle HTTP concerns; services should handle application behavior.

### Dependency Injection

The app uses:

```csharp
builder.Services.AddScoped<ITaskService, DatabaseTaskService>();
```

Key idea: ASP.NET Core creates and provides dependencies for you.

### DbContext

`AppDbContext` is the bridge between C# and the database:

```csharp
public class AppDbContext : DbContext
{
    public DbSet<TodoTask> TodoTasks => Set<TodoTask>();
}
```

Key idea: `DbSet<TodoTask>` represents a database table.

### PostgreSQL Registration

`Program.cs` registers EF Core with PostgreSQL:

```csharp
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
```

Key idea: the connection string tells EF Core where the database is.

### Scoped Lifetime

`DatabaseTaskService` is registered as scoped because it depends on `AppDbContext`.

Key idea: one request gets one `DbContext`; sharing a `DbContext` globally with `Singleton` is unsafe.

### Async Service Methods

The service interface now uses async methods:

```csharp
Task<PagedResult<TodoTask>> GetAllAsync(
    TaskQueryParameters query,
    CancellationToken cancellationToken = default);
Task<TodoTask?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
Task<TodoTask> CreateAsync(CreateTaskRequest request, CancellationToken cancellationToken = default);
Task<TodoTask?> UpdateAsync(int id, UpdateTaskRequest request, CancellationToken cancellationToken = default);
Task<TodoTask?> CompleteAsync(int id, CancellationToken cancellationToken = default);
Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
```

Key idea: real database calls should be async and should accept a cancellation token so the server can stop waiting on work the client no longer needs.

### Migrations and Persistence

Migrations were created and applied. The API is connected to PostgreSQL running in Docker.

- DataGrip is installed for inspecting the database directly.
- API calls have been verified to persist data across restarts.
- A later migration added `DueDate` to `TodoTask`.

### Validation and Error Handling

The API now has request validation and global error handling:

```csharp
builder.Services.AddProblemDetails();
builder.Services.AddValidation();

app.UseExceptionHandler();
app.UseStatusCodePages();
```

Request DTOs also have validation attributes:

```csharp
public record CreateTaskRequest(
    [property: Required]
    [property: MaxLength(200)]
    string Title
);
```

Key idea: validate at the boundary before data reaches the service or database, and return consistent errors using the ProblemDetails pattern.

### Service Tests

The project has xUnit tests for `DatabaseTaskService` using SQLite in memory.

Test coverage includes:

- Create task
- Get all tasks in order
- Get task by ID
- Missing task returns `null`
- Update task
- Complete task
- Delete task
- Missing delete returns `false`

Key idea: service tests verify application behavior without sending real HTTP requests.

### OpenAPI Response Metadata

The endpoints now use metadata such as:

```csharp
.Produces<TaskResponse>(StatusCodes.Status200OK)
.ProducesValidationProblem()
.ProducesProblem(StatusCodes.Status404NotFound)
```

Key idea: OpenAPI should describe the real API contract, including response DTOs and expected status codes.

### Scalar API Reference UI

The project uses Scalar to show a visual API documentation page in development:

```csharp
app.MapOpenApi();
app.MapScalarApiReference();
```

Useful local URLs:

- `http://localhost:5056/openapi/v1.json` - machine-readable OpenAPI JSON
- `http://localhost:5056/scalar/v1` - visual API documentation UI

Key idea: OpenAPI JSON is the contract; Scalar is a friendly UI that reads that contract.

### HTTP Integration Tests

The project has `TasksApiTests` using `WebApplicationFactory<Program>`.

The tests call endpoints through HTTP and verify:

- OpenAPI documents expected status codes
- `GET /tasks` returns `200 OK`
- `GET /tasks/{id}` returns `200 OK` or `404 Not Found`
- `POST /tasks` returns `201 Created` with a `Location` header
- invalid `POST` and `PUT` requests return `400 Bad Request`
- `PUT /tasks/{id}` returns `200 OK` or `404 Not Found`
- `PATCH /tasks/{id}/complete` returns `200 OK` or `404 Not Found`
- `DELETE /tasks/{id}` returns `204 No Content` or `404 Not Found`

Key idea: service tests verify application behavior; integration tests verify routing, validation, error handling, dependency injection, serialization, and database wiring together.

## Important Concepts Recently Learned

### 1. Response DTOs

Endpoints now return `TaskResponse` instead of raw `TodoTask` entities. This keeps the internal database shape separate from the public API contract and makes future changes easier.

A response DTO is what the client receives, separate from the entity:

```csharp
public record TaskResponse(
    int Id,
    string Title,
    bool IsDone,
    DateTime? DueDate
);
```

The endpoint or service maps from entity to response before returning:

```csharp
static TaskResponse ToResponse(TodoTask task) =>
    new(task.Id, task.Title, task.IsDone, task.DueDate);
```

Key idea: clients should never depend directly on your database entity shape. You control exactly what fields go out.

### 2. HTTP Semantics

The API should intentionally use HTTP status codes and response shapes:

- `200 OK` for successful reads and updates
- `201 Created` for successful creates
- `204 No Content` for successful deletes
- `400 Bad Request` for invalid input
- `404 Not Found` for missing resources
- `409 Conflict` for future concurrency conflicts

Things to learn:

- `Location` header on `201 Created`
- When to use `PUT` vs `PATCH`
- Idempotency: repeating the same request should have predictable behavior
- Why `DELETE` usually returns no body

Key idea: REST APIs are easier to consume when status codes and response bodies are predictable.

### 3. Database Table Mapping

EF Core will infer a table from `DbSet<TodoTask>`, but important rules should be explicit.

Things to learn:

- Default table names
- Primary keys
- Column names
- Required vs optional properties
- Max lengths
- Default values
- Indexes
- How to customize mapping with `OnModelCreating`

Possible improvement:

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<TodoTask>(entity =>
    {
        entity.Property(task => task.Title)
            .IsRequired()
            .HasMaxLength(200);

        entity.HasIndex(task => task.IsDone);
        entity.HasIndex(task => task.DueDate);
    });
}
```

Key idea: request validation protects the app boundary; database constraints protect the data itself.

### 4. Migration Workflow

Migrations are more than "create and apply."

Things to learn:

- Inspect generated migration files before applying them
- Apply migrations to a local database
- Roll back a migration locally
- Understand when a schema change can destroy data
- Keep migrations committed with the code that requires them

Useful commands:

```powershell
dotnet ef migrations add AddTodoTaskConstraints
dotnet ef database update
dotnet ef migrations remove
```

Key idea: migrations are production database change scripts. Treat them carefully.

### 5. Tracking vs No Tracking

Current read methods use:

```csharp
.AsNoTracking()
```

Key idea:

- Use tracking when you want to update an entity.
- Use no tracking when you only want to read data.

### 6. HTTP Integration Tests

Service tests are done, and the API now also has integration tests that call the API through HTTP.

Example shape:

```csharp
public class TasksApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    // Sends real HTTP requests through the entire pipeline.
    // Uses a separate test database, not the development database.
}
```

Test scenarios:

- `GET /tasks` returns `200 OK`
- `POST /tasks` with valid input returns `201 Created`
- `POST /tasks` with invalid input returns `400 Bad Request`
- `GET /tasks/{id}` for missing task returns `404 Not Found`
- `DELETE /tasks/{id}` returns `204 No Content`

Key idea: service tests verify business behavior; integration tests verify routing, validation, error handling, dependency injection, serialization, and database wiring together.

### 7. OpenAPI / Swagger Contract

The project already registers OpenAPI:

```csharp
builder.Services.AddOpenApi();
app.MapOpenApi();
```

Things to learn:

- How OpenAPI describes endpoints
- Request schemas
- Response schemas
- Status codes in the generated contract
- How response DTOs improve API documentation

Key idea: OpenAPI is the machine-readable contract for your API. Good DTOs make the contract cleaner.

### 8. Configuration and Secrets

The API uses configuration for the database connection string.

Things to learn:

- `appsettings.json`
- `appsettings.Development.json`
- Environment variables
- `.env` file for local development (gitignored)
- `.env.example` committed with fake values so teammates know what keys are needed
- Why real passwords should not be committed
- How Docker Compose reads `.env` and passes values to the API

Key idea: configuration changes per environment; code should not. The `.env` file is the most portable and team-friendly approach across stacks.

### 9. CancellationToken

ASP.NET Core can tell your code when the client disconnected or the request was cancelled.

Example:

```csharp
app.MapGet("/tasks", async (
    TaskQueryParameters query,
    ITaskService taskService,
    CancellationToken cancellationToken) =>
{
    var tasks = await taskService.GetAllAsync(query, cancellationToken);
    return Results.Ok(tasks);
});
```

Key idea: async methods that call the database should accept and pass through `CancellationToken` so the server can stop work when the HTTP request is cancelled.

### 10. Middleware Pipeline (Onion Model)

`app.Use*` calls register middleware that wraps everything registered after it, like nested function calls. A request dives in through the nesting, hits the route handler, then the response unwinds back out through the same nesting in reverse order.

Current pipeline order in `Program.cs`:

```text
UseExceptionHandler
  -> UseStatusCodePages
       -> UseHttpsRedirection
            -> route handlers
```

Same shape as nested JS callbacks:

```js
function a(next) {
  console.log("a: before");
  next();
  console.log("a: after");
}
function b(next) {
  console.log("b: before");
  next();
  console.log("b: after");
}
a(() => b(() => console.log("handler runs")));
// a: before -> b: before -> handler runs -> b: after -> a: after
```

In C#, the equivalent shape:

```csharp
app.Use(async (context, next) =>
{
    // runs on the way in
    await next(context);
    // runs on the way out (or in a catch block, if something downstream threw)
});
```

`UseExceptionHandler` is registered first so it wraps everything else in a try/catch - an exception thrown in a route handler propagates back up the call stack and gets caught there. `UseStatusCodePages` instead checks the response that comes back: if it has an error status code (4xx/5xx) and an empty body, it fills in a `ProblemDetails` body.

Key idea: registration order = wrapping order. Code before `next()` runs on the way in; code after `next()` (or a catch block) runs on the way out. One pass, not two - request and response are the same call stack diving in and unwinding.

### 11. ASP.NET Core API Surface Patterns

Almost every call in `Program.cs` falls into one of a handful of naming buckets. Recognizing the bucket matters more than memorizing the specific method name - autocomplete fills in the rest once you know which bucket you're in.

| Prefix | Bucket | Example | Where |
| --- | --- | --- | --- |
| `builder.Services.Add*` | Register a service into DI | `AddDbContext`, `AddScoped` | `Program.cs:18-30` |
| `app.Use*` | Add middleware to the pipeline | `UseExceptionHandler` | `Program.cs:48-52` |
| `app.Map*` | Register a route | `MapGet`, `MapPost` | `Program.cs:54-133` |
| `Results.*` | Build an HTTP response | `Results.Ok`, `Results.ValidationProblem` | `Program.cs:62,72,82-83` |
| `.Produces*` | OpenAPI response metadata only, no runtime effect | `.Produces<T>`, `.ProducesProblem` | `Program.cs:74-75` |

Key idea: when an unfamiliar method shows up, identify its bucket first (DI registration vs middleware vs routing vs response-building vs docs metadata). The bucket tells you what the call *does*; autocomplete and hover-docs tell you the specific name. This pattern generalizes beyond `Program.cs` - most ASP.NET Core APIs follow the same prefix-as-category convention.

## Future Backend Topics

These are important backend concepts, but they should come after response DTOs, database constraints, and integration tests.

### EF Core Relationships

Your current `TodoTask` has no owner. Real apps need relations.

Example: a `User` who owns many `TodoTask` rows.

- One-to-many: `User` -> `TodoTask`
- Foreign keys: `UserId`
- Navigation properties: `public User User { get; set; }`
- Loading related data: `Include()` and `ThenInclude()`
- Cascade delete: when a user is deleted, their tasks can be deleted too

Key idea: model ownership before adding serious authorization. Auth is clearer when a task actually belongs to a user.

### Transactions and ACID

A transaction groups multiple database operations so they either all succeed or all fail together.

```csharp
await using var transaction = await _context.Database.BeginTransactionAsync();
try
{
    // multiple operations here
    await _context.SaveChangesAsync();
    await transaction.CommitAsync();
}
catch
{
    await transaction.RollbackAsync();
    throw;
}
```

Key idea: without transactions, a crash halfway through a multi-step operation can leave the database in a broken state.

ACID is the reliability model behind database transactions:

- Atomicity: all changes in the transaction happen, or none do
- Consistency: database rules and constraints remain valid
- Isolation: concurrent transactions do not corrupt each other
- Durability: committed changes survive crashes and restarts

PostgreSQL already gives strong transactional behavior for normal EF Core writes. The learning goal is to know when one `SaveChangesAsync()` is enough and when a workflow needs an explicit transaction around multiple operations.

Learn before: idempotency, background jobs, and cron jobs that modify multiple rows in one run.

### Timeouts, Retries, and Exponential Backoff

Timeouts prevent the API or worker from waiting forever when a database, queue, cache, or external HTTP service is slow.

Retries handle temporary failures, but they can also make outages worse if every request retries immediately.

Things to learn:

- Set explicit timeouts for outbound HTTP calls and queue operations
- Avoid unbounded waits in background workers
- Retry only operations that are safe to repeat
- Use exponential backoff instead of retrying instantly
- Add jitter so many clients do not retry at the exact same time
- Stop retrying after a clear limit

Key idea: timeouts define when you stop waiting; retries define when you try again. Both need limits.

Learn before: idempotency, outbox publishing, queue consumers, and circuit breakers.

### Idempotency and Safe Retries

Idempotency means the same request can be repeated multiple times but produces the same final effect.

This matters because clients, background jobs, and distributed systems often retry after timeouts.

Example problem:

```text
Client sends POST /orders
Server creates order
Network times out before client receives response
Client retries POST /orders
Server creates duplicate order
```

A common API pattern is an idempotency key:

```http
POST /orders
Idempotency-Key: 8f4b5c6e-7a90-4c3e-b1d2-123456789abc
```

The server stores the key and the result. If the same key is received again, the server returns the original result instead of creating a duplicate operation.

Concepts to learn:

- Idempotent vs non-idempotent operations
- Why `GET` and `PUT` are naturally safer to retry than many `POST` operations
- `Idempotency-Key` headers
- Unique database constraints for duplicate prevention
- Storing request key, operation status, and response/result
- Retry-safe webhook processing
- Background job deduplication

Practice idea:

```text
Add Idempotency-Key support to a POST endpoint.
Store the key in PostgreSQL with a unique constraint.
If the request is retried, return the same result instead of creating a duplicate row.
```

Key idea: retries are normal. Idempotency makes retries safe.

Learn after: HTTP semantics, validation, database constraints, transactions, and error handling.

### Background Jobs

Background jobs are work that happens outside the main HTTP request flow.

Examples:

- Send an email after a task is created
- Process an uploaded file after the API accepts it
- Generate a report without making the client wait
- Retry a failed external API call later

ASP.NET Core concept to learn first:

```csharp
BackgroundService
```

Libraries to consider later:

- Hangfire
- Quartz.NET
- Coravel

Key idea: the API can respond quickly while slower work continues separately.

Related note: `docs/background-jobs-workers-and-queues.md`

### Outbox Pattern

The outbox pattern protects work that must update the database and trigger something outside the database.

Example problem:

```text
API creates a task
Database save succeeds
API tries to send a notification
Notification send fails
```

Now the task exists, but the side effect did not happen. Retrying safely is hard if the side effect was not recorded anywhere.

The outbox pattern stores the business change and the pending side effect in the same database transaction:

```text
Transaction:
  insert todo_task
  insert outbox_message
Commit
```

A background worker later reads unprocessed outbox messages and sends the notification, webhook, email, or event. If sending fails, the worker can retry because the pending work is still stored in PostgreSQL.

Concepts to learn:

- Outbox table design
- Storing event type, payload, created time, processed time, and retry count
- Processing messages with `BackgroundService`
- Marking messages as processed only after work succeeds
- Retrying failed messages safely
- Avoiding duplicate side effects with idempotent consumers

Practice idea:

```text
When a task is created, also insert an outbox message in the same transaction.
Create a BackgroundService that reads unprocessed messages and marks them processed.
Start with logging the message before adding real email, webhook, or queue behavior.
```

Key idea: transactions protect the database change; the outbox pattern makes external side effects retryable and recoverable.

Learn after: transactions, idempotency, and basic background jobs.

### Message Queues

Message queues let one part of the system publish work and another part process it later.

Examples:

- API publishes `TaskCreated`
- Worker sends a notification
- Worker calls an external webhook
- Worker retries failed delivery without blocking the original API request

Tools to learn eventually:

- RabbitMQ - good local learning broker for queues and exchanges
- Azure Service Bus or AWS SQS - common cloud queue services
- Kafka - useful later for high-volume event streams, but not the first queue to learn

Core concepts:

- Producer: sends a message
- Broker: stores and delivers messages
- Consumer: receives and processes messages
- Acknowledgement: consumer confirms successful processing
- Retry: failed messages are attempted again
- Dead-letter queue: messages that keep failing are moved aside for inspection

Practice idea:

```text
When a task is created, write an outbox message in PostgreSQL.
A BackgroundService reads the outbox and publishes the message to RabbitMQ.
A separate worker consumes the message and logs or sends a notification.
Only mark the outbox message as published after RabbitMQ accepts it.
```

Key idea: a queue decouples services and workers, but it does not replace the database transaction. Use the outbox pattern to bridge the database change and queue publish safely.

Learn after: background jobs, transactions, idempotency, and outbox.

Related note: `docs/background-jobs-workers-and-queues.md`

### Change Data Capture (CDC)

Change Data Capture streams database changes from the transaction log instead of having app code poll tables for new rows.

Example shape:

```text
PostgreSQL transaction log
  -> CDC connector
  -> event stream / message broker
  -> consumers
```

CDC is powerful because it can publish changes after they are committed without adding publish logic to every write path. It is also more operationally advanced than a basic outbox worker.

Things to learn:

- Transaction logs and committed database changes
- CDC connectors such as Debezium
- Event streams built from database changes
- Why CDC can replace polling
- Schema changes and event compatibility
- Operational concerns: connector downtime, offsets, replay, and duplicate events

Key idea: outbox is the best first pattern for this project. CDC is a later event-streaming option once database transactions, outbox processing, queues, and idempotent consumers are understood.

Learn after: transactions, outbox, message queues, idempotent consumers, and observability.

### Saga Pattern

A saga coordinates a business workflow that spans multiple services or independent transactional boundaries.

Example:

```text
Create task
  -> assign owner
  -> send notification
  -> update analytics
```

If one step fails, the system cannot roll back everything with one database transaction. Instead, each step either completes or triggers a compensating action.

Things to learn:

- Local transactions per step
- Compensating actions
- Orchestration vs choreography
- Saga state storage
- Timeout handling inside long-running workflows
- Idempotent message handlers
- Failure visibility and manual repair paths

Key idea: a saga is not needed for simple CRUD. It becomes useful when one user action becomes a multi-step workflow across services, queues, workers, or external systems.

Learn after: message queues, outbox, idempotency, background workers, distributed tracing, and basic service boundaries.

### Cron Jobs / Scheduled Jobs

Cron jobs are work that runs on a time schedule.

Examples:

- Every morning, send task reminders
- Every night, clean up old completed tasks
- Every hour, check for overdue tasks
- Every week, generate summary reports

Key idea: background jobs are usually triggered by an event, while cron jobs are triggered by time.

Learn after:

- EF Core relationships
- Querying related data
- Transactions
- Idempotency and outbox processing
- Message queues
- Integration tests
- Error handling and logging

## Extended Learning Path

These topics come after the current project goals are complete. Each builds on the previous one.

### Phase 1: Users, Relationships, and Auth

**EF Core Relationships**

Start here so the data model has real ownership.

- `User` table
- `TodoTask.UserId`
- One user owns many tasks
- Query only the tasks for a specific user

**JWT Authentication and Authorization**

Every real API needs this. Users should only see their own tasks.

- `AddAuthentication()` + `AddJwtBearer()` in `Program.cs`
- `[Authorize]` attribute on endpoints
- Claims: embed user ID in the token so the service knows who is asking
- Role-based access: `[Authorize(Roles = "Admin")]`
- Refresh tokens: short-lived access tokens + long-lived refresh tokens

Key idea: the API trusts a signed token, not a session. Authorization rules use the user ID from claims.

**Optimistic Concurrency**

Learn what happens when two clients update the same task at the same time.

- Row version / concurrency token
- Conflict detection
- `409 Conflict`
- Client retry or refresh behavior

Key idea: concurrent writes are normal in real systems. The API should detect stale updates instead of silently overwriting data.

### Phase 2: API Maturity

**Route Groups and Endpoint Organization**

As `Program.cs` grows, group related endpoints instead of leaving every route directly at the top level.

```csharp
var tasks = app.MapGroup("/tasks");

tasks.MapGet("/", ...);
tasks.MapGet("/{id:int}", ...);
tasks.MapPost("/", ...);
```

Things to learn:

- `MapGroup()`
- Endpoint extension methods such as `app.MapTaskEndpoints()`
- Shared route prefixes
- Shared endpoint metadata
- Keeping HTTP wiring readable without jumping to full Clean Architecture

Key idea: organize endpoints when `Program.cs` starts getting crowded, but do not add heavy architecture before the app needs it.

**Pagination, Filtering, and Sorting**

`GET /tasks` returning every row is risky because one endpoint can become slow, memory-heavy, and expensive as the table grows.

The endpoint now accepts optional query params:

```text
GET /tasks?pageNumber=1&pageSize=10&isDone=false&search=api&sortBy=dueDate&sortDirection=desc
```

The response is now a wrapper instead of a bare array:

```json
{
  "items": [],
  "totalCount": 0,
  "pageNumber": 1,
  "pageSize": 10,
  "totalPages": 0
}
```

Key EF Core pattern:

```csharp
var query = dbContext.TodoTasks.AsNoTracking();

query = query.Where(...);      // filtering first
var total = await query.CountAsync();
query = query.OrderBy(...);    // stable sorting before paging
var items = await query
    .Skip((pageNumber - 1) * pageSize)
    .Take(pageSize)
    .ToListAsync();
```

Key idea: list endpoints must always be bounded. Filter before counting, sort before paging, and return paging metadata so clients know whether more data exists.

**API Versioning and Backward Compatibility**

Production APIs cannot freely break existing clients.

Things to learn:

- Versioning routes or contracts when response shapes change
- Keeping old fields long enough for clients to migrate
- Adding fields safely without breaking clients
- Deprecating endpoints intentionally
- Contract tests for important API behavior

Key idea: a real API is a contract. Production changes must consider existing clients.

**FluentValidation**

Data Annotations work for simple rules. FluentValidation is better for complex ones.

```csharp
public class CreateTaskRequestValidator : AbstractValidator<CreateTaskRequest>
{
    public CreateTaskRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
    }
}
```

Key idea: validation rules live in their own class, not scattered across models.

**Caching**

Two layers:

- `IMemoryCache` - in-process, fast, single server
- Redis - distributed, survives restarts, shared across multiple servers

Learn in-memory first. Redis comes after.

Key idea: cache data that is read often and changes rarely. Never cache user-specific sensitive data without careful scoping.

### Phase 3: Observability and Operations

**Structured Logging with Serilog**

`Console.WriteLine` is not production logging. Serilog gives you structured, searchable log output with levels and sinks.

```csharp
Log.Information("Task {TaskId} created by user {UserId}", task.Id, userId);
```

- Log levels: `Verbose`, `Debug`, `Information`, `Warning`, `Error`, `Fatal`
- Sinks: console, file, Seq
- Structured output: logs are queryable fields, not plain strings

Key idea: logs are your visibility into what the app did in production.

**Health Checks**

Built into ASP.NET Core. Kubernetes and load balancers use this endpoint to know if the app is alive:

```csharp
app.MapHealthChecks("/health");
```

Things to learn:

- Liveness: is the process alive?
- Readiness: can the app serve traffic?
- Dependency checks for PostgreSQL, Redis, or a message broker

Key idea: production systems need a standard way to check app health without calling business endpoints.

**Metrics and OpenTelemetry**

Logs tell you what happened in individual events. Metrics and traces tell you how the system behaves over time and across services.

Things to learn:

- Request rate, error rate, and latency
- Database query duration
- Queue publish and consume counts
- Background job success and failure counts
- Distributed traces across API, database, queue, and worker
- OpenTelemetry basics

Key idea: production debugging needs more than logs. You need enough telemetry to see latency, failures, and dependencies.

**Prometheus and Grafana**

Prometheus stores time-series metrics by scraping the app's metrics endpoint. Grafana turns those metrics into dashboards.

Learn this after the app emits useful metrics. Otherwise, dashboarding becomes decoration instead of operational feedback.

Things to learn:

- Exposing a `/metrics` endpoint
- Prometheus scrape targets and scrape intervals
- Grafana dashboards for request rate, error rate, and latency
- Dashboards for background job failures, queue depth, and database behavior
- Why percentiles such as P95 and P99 matter more than average latency

Key idea: OpenTelemetry describes and exports telemetry; Prometheus stores metrics; Grafana visualizes them.

**Alerting and Operational Signals**

Monitoring is incomplete without deciding what should wake someone up or trigger investigation.

Examples:

- Error rate is above normal
- P95 or P99 latency is too high
- Database connections are exhausted
- Queue depth is growing
- Background jobs are failing repeatedly

Key idea: alerts should be based on user impact and system risk, not just noisy logs.

**GitHub Actions / CI**

Run tests automatically on every push:

```yaml
- name: Run tests
  run: dotnet test
```

Key idea: if tests only run locally, they will eventually be skipped. Automate them.

### Phase 4: Production Readiness

**Timeouts**

Production systems spend a lot of time waiting on things that can fail: databases, queues, caches, HTTP APIs, and file storage.

Things to learn:

- Set explicit timeouts for outbound calls
- Make background workers stop waiting when work is cancelled
- Keep database transactions short
- Choose different timeout values for user-facing requests and background work
- Log timeout failures clearly enough to identify the slow dependency

Key idea: every external wait should have a limit. Without a timeout, one slow dependency can tie up app resources indefinitely.

**Retries and Exponential Backoff**

Retries are useful for temporary failures such as network blips, busy services, or a queue broker that briefly disconnects.

Things to learn:

- Retry only safe or idempotent operations
- Use exponential backoff instead of retrying instantly
- Add jitter to avoid many callers retrying at the same time
- Set a maximum retry count or maximum retry duration
- Avoid retry storms during an outage
- Record retry attempts in logs or metrics

Key idea: retries are not a substitute for correctness. They must be bounded, delayed, observable, and paired with idempotency.

**Circuit Breakers**

Circuit breakers stop calling a dependency that is repeatedly failing, giving it time to recover and preventing the caller from wasting resources.

Things to learn:

- Open, half-open, and closed circuit states
- Failure thresholds
- Recovery windows
- Fallback behavior
- How circuit breakers differ from retries
- Why circuit breakers are usually for outbound dependencies, not local validation failures

Key idea: failure is normal. Resilience means failing predictably, retrying safely, and not making an outage worse.

**Graceful Shutdown**

When the app is stopped during deploy or restart, it should stop accepting new work and finish or safely abandon current work.

Things to learn:

- `CancellationToken` propagation
- Finishing in-flight HTTP requests
- Stopping background workers cleanly
- Not losing queue messages during shutdown
- Container stop timeouts

Key idea: deploys and restarts are normal production events. Shutdown behavior is part of correctness.

**Docker Compose**

You already run PostgreSQL in Docker. The next step is composing API + PostgreSQL + Redis together:

```yaml
services:
  api:
    build: .
    depends_on: [db, cache]
  db:
    image: postgres
  cache:
    image: redis
```

Key idea: one command (`docker compose up`) starts the entire stack.

**Deployment, Rollback, and Environments**

Production learning should include how code moves from local development to a running environment.

Things to learn:

- Separate local, test, staging, and production configuration
- Build immutable container images
- Run migrations intentionally during deployment
- Roll back app code safely
- Understand when database migrations cannot be rolled back easily
- Smoke-test after deployment

Key idea: production is not just code running somewhere. It is code, configuration, data, migration state, and rollback strategy.

**Secrets Management**

`.env` is good for local development, but production secrets need managed storage and access control.

Things to learn:

- Environment variables in deployment platforms
- Secret stores such as cloud secret managers or Vault
- Rotating credentials
- Avoiding secrets in logs and error responses
- Least-privilege database users

Key idea: local secret handling teaches the shape; production secret handling adds access control, rotation, and auditability.

**CORS**

When a browser frontend calls this API from a different origin, the browser blocks the request unless the API explicitly allows it.

```csharp
builder.Services.AddCors(options =>
    options.AddPolicy("AllowFrontend", policy =>
        policy.WithOrigins("http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod()));

app.UseCors("AllowFrontend");
```

Key idea: CORS is enforced by the browser, not the API. The API must opt in to allow cross-origin requests.

**Rate Limiting**

Built into ASP.NET Core 7+. Prevents abuse:

```csharp
builder.Services.AddRateLimiter(options =>
    options.AddFixedWindowLimiter("fixed", o =>
    {
        o.PermitLimit = 100;
        o.Window = TimeSpan.FromMinutes(1);
    }));
```

Key idea: protect public endpoints from being hammered.

**Security Hardening**

Authentication is only one part of production security.

Things to learn:

- HTTPS and reverse proxy behavior
- Secure headers
- Password hashing if the app stores passwords
- Account lockout or abuse protection
- Authorization checks at every resource boundary
- Avoiding sensitive data in logs
- Dependency vulnerability scanning
- OWASP API risks

Key idea: production security is layered. Auth answers who the user is; authorization, transport security, safe logging, and dependency hygiene reduce the rest of the risk.

**Load Testing and Capacity Checks**

A system can be correct at one request per second and broken at one hundred.

Things to learn:

- Basic load tests with realistic traffic
- Latency percentiles, not just average latency
- Database connection pool limits
- Rate limits under load
- Queue backlog behavior
- Bottleneck identification

Key idea: load testing teaches where the system bends before real users find it.

### Phase 5: Architecture and Advanced Data Access

**Clean Architecture**

Organizes code into four layers with strict dependency rules:

```text
Domain          -> core entities and interfaces
Application     -> use cases, service interfaces, DTOs
Infrastructure  -> EF Core, external services, email, caching
API             -> Minimal API endpoints, request/response mapping
```

Key idea: the domain does not know about the database. The database is a detail.

Do not rush this. The current project is still small enough that premature layering would add more confusion than value.

**CQRS + MediatR**

CQRS = Command Query Responsibility Segregation. Reads and writes are separate.

```csharp
// Command: changes state
record CreateTaskCommand(string Title) : IRequest<TaskDto>;

// Query: reads state
record GetTaskByIdQuery(int Id) : IRequest<TaskDto?>;
```

MediatR is a common .NET library for dispatching these without direct coupling between layers.

Key idea: each operation has one handler. This can prevent bloated service classes in larger apps.

**Dapper**

EF Core adds overhead. For performance-critical read queries, Dapper lets you write raw SQL and map results to C# objects with very little overhead.

Key idea: use EF Core for normal CRUD and most writes; consider Dapper later for hot read paths where performance actually matters.

## Recommended Next Steps

### Step 1: Add Users and EF Core Relationships

Add a `User` entity and connect `TodoTask` to it with a foreign key.

Expected result: tasks have ownership, which makes authentication and authorization easier to understand.

### Step 2: Add JWT Authentication and Ownership Authorization

Require a signed-in user and make sure users only access their own tasks.

Expected result: the API moves from "task CRUD" to a real multi-user backend.

### Step 3: Learn Transactions, Timeouts, Retries, Idempotency, Background Jobs, Outbox, and Message Queues

Use these once one user action needs multiple database writes or a reliable side effect.

Expected result: multi-step operations become safer under timeouts, retries, failures, background processing, and asynchronous worker communication.

### Step 4: Add Production-Readiness Basics

Add structured logging, health checks, metrics/tracing, Prometheus/Grafana dashboards, CI, Docker Compose, deployment/rollback basics, secure secret handling, CORS, rate limiting, resilience policies, and load testing.

Expected result: the API becomes easier to run, test, observe, deploy, recover, and protect outside local development.

### Step 5: Explore CDC and Sagas in a Distributed System

After outbox, queues, workers, idempotent consumers, and observability are comfortable, move CDC and saga practice into the distributed systems learning path.

Expected result: event streaming and cross-service workflows are learned after the simpler reliability patterns are already clear.

## Learning Checklist

### Done

- [x] Created a minimal ASP.NET Core API
- [x] Added Todo endpoints
- [x] Created model and request DTOs
- [x] Created service interface
- [x] Used in-memory service
- [x] Added EF Core packages
- [x] Created `AppDbContext`
- [x] Registered PostgreSQL provider
- [x] Added `DatabaseTaskService`
- [x] Refactored service methods to async
- [x] Switched DI from singleton to scoped
- [x] Installed or confirmed PostgreSQL is running in Docker
- [x] Confirmed connection string
- [x] Created initial migration
- [x] Applied migration to database
- [x] Added `DueDate` migration
- [x] Tested persistence through API calls
- [x] Added global error handler (`UseExceptionHandler` + ProblemDetails)
- [x] Added validation to request DTOs (`[Required]`, `[MaxLength]`)
- [x] Tested bad and good requests
- [x] Added xUnit service tests for `DatabaseTaskService`
- [x] Added response DTOs and mapped entities before returning to clients
- [x] Learned HTTP semantics in the current endpoints
- [x] Added explicit OpenAPI response metadata
- [x] Added Scalar API reference UI
- [x] Added HTTP integration tests (`WebApplicationFactory`, test DB)
- [x] Reviewed the OpenAPI contract through a test
- [x] Learned EF Core mapping customization (`OnModelCreating`)
- [x] Added database constraints and indexes
- [x] Created, inspected, and applied a migration for constraints
- [x] Learned configuration and secrets
- [x] Added `CancellationToken` support
- [x] Pagination, filtering, and sorting on list endpoints
- [x] Learned middleware pipeline execution order (onion/call-stack model)
- [x] Learned ASP.NET Core naming-prefix patterns (`Add*`/`Use*`/`Map*`/`Results.*`/`.Produces*`)
- [x] Route groups and endpoint organization

### Next

- [ ] EF Core relationships (`User` -> `TodoTask`)
- [ ] Querying related data with `Include()`
- [ ] JWT authentication (`AddJwtBearer`, `[Authorize]`, claims)
- [ ] Ownership-based authorization

### Later

- [ ] Transactions and ACID (`BeginTransactionAsync`, rollback, ACID guarantees)
- [ ] Timeouts for outbound calls and worker waits
- [ ] Retries and exponential backoff
- [ ] Idempotency and safe retries (`Idempotency-Key`, duplicate prevention)
- [ ] Background jobs with `BackgroundService`
- [ ] Outbox pattern for reliable side effects
- [ ] Message queues (`RabbitMQ`, producers, consumers, ack/retry/dead-letter)
- [ ] Change Data Capture (CDC)
- [ ] Saga pattern for distributed workflows
- [ ] Cron jobs / scheduled jobs
- [ ] Role-based authorization
- [ ] Refresh tokens
- [ ] Optimistic concurrency and `409 Conflict`
- [ ] FluentValidation
- [ ] API versioning and backward compatibility
- [ ] `IMemoryCache` caching
- [ ] Redis distributed caching
- [ ] Structured logging with Serilog
- [ ] Health checks (`MapHealthChecks`)
- [ ] Metrics and tracing with OpenTelemetry
- [ ] Prometheus and Grafana dashboards
- [ ] Alerting and operational signals
- [ ] GitHub Actions CI
- [ ] Docker Compose (API + PostgreSQL + Redis)
- [ ] Deployment, rollback, and environment separation
- [ ] Production secrets management
- [ ] CORS (`AddCors`, `UseCors`)
- [ ] Rate limiting (`AddRateLimiter`)
- [ ] Circuit breakers for failing dependencies
- [ ] Graceful shutdown for HTTP requests and workers
- [ ] Security hardening and dependency vulnerability scanning
- [ ] Load testing and capacity checks
- [ ] Clean Architecture
- [ ] CQRS + MediatR
- [ ] Dapper

## Good Mental Model

Think of the app like this:

```text
HTTP request
  -> Program.cs endpoint
  -> request DTO validation
  -> query parameter validation
  -> ITaskService
  -> DatabaseTaskService
  -> AppDbContext
  -> PostgreSQL
  -> response DTO
  -> paging metadata
  -> HTTP response
```

Each layer has a job:

- Endpoint: handles HTTP
- Request DTO: describes and validates client input
- Query parameters: describe filtering, sorting, and paging choices
- Service: handles app behavior
- DbContext: handles database access
- PostgreSQL: stores data permanently
- Response DTO: controls what the client receives
- Paging metadata: tells the client how much data matched and whether more pages exist

## Current Recommendation

Do not add too many abstractions yet. The current project is at a good learning size.

The next best move is **users and EF Core relationships**. The task endpoints are now organized behind `app.MapTaskEndpoints()`, so the next useful backend concept is ownership: a user owns many tasks.

After that, add authentication and ownership-based authorization. Keep Clean Architecture, CQRS, MediatR, and Dapper for later, when the app is large enough for those tools to solve real problems.
