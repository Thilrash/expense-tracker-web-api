using ExpenseTracker.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Testcontainers.PostgreSql;

namespace ExpenseTracker.Tests.Integration;

[CollectionDefinition("api")]
public class ApiCollection : ICollectionFixture<ApiFactory>;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:17")
        .Build();

    public ApiFactory()
    {
        _postgres.StartAsync().GetAwaiter().GetResult();

        // Program.cs reads configuration right away, so environment variables are the reliable way in
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", _postgres.GetConnectionString());
        Environment.SetEnvironmentVariable("Jwt__SigningKey", "integration-tests-signing-key-0123456789-abcdefghijklmnop");
        Environment.SetEnvironmentVariable("RateLimiting__PermitLimit", "100000");
        Environment.SetEnvironmentVariable("RateLimiting__AuthPermitLimit", "100000");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing"); // so developer user-secrets are never loaded
        builder.ConfigureLogging(logging => logging.ClearProviders());
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        // Apply the real migrations, which tests them too
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();

        return host;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}