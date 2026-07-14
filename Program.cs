using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using TaskBoard.Api.Data;
using TaskBoard.Api.Endpoints;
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

app.MapTaskEndpoints();

app.Run();

public partial class Program;
