using ExpenseTracker.Api.Infrastructure;
using ExpenseTracker.Core.Abstractions;
using Scalar.AspNetCore;
using ExpenseTracker.Data;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options => options.Filters.Add<FluentValidationFilter>());
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("Default") 
    ?? throw new InvalidOperationException("Connection string 'Default' is not found.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");

// TEMPORARY: replaced by a JWT-based implementation in Step 6
builder.Services.AddScoped<ICurrentUser, DevCurrentUser>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // OpenAPI JSON at /openapi/v1.json
    app.MapScalarApiReference(); // interactive docs at /scalar
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

// Lets integration tests start the app later (Step 8)
public partial class Program;