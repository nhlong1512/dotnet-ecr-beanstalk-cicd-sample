using ECommerce.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;

namespace ECommerce.IntegrationTests.Common;

/// <summary>
/// Hosts the real API in memory against a throwaway SQL Server container,
/// so tests exercise the full stack: HTTP → controller → service → EF Core → SQL Server.
/// </summary>
public sealed class IntegrationTestWebFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _dbContainer = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public async Task InitializeAsync()
    {
        await _dbContainer.StartAsync();

        // Same migrations as production: creates tables, constraints and seed data.
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.MigrateAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Overrides appsettings so the API talks to the container instead of the developer's database.
        builder.UseSetting("ConnectionStrings:DefaultConnection", _dbContainer.GetConnectionString());

        // appsettings.Development.json is not in source control, so tests bring their own signing key.
        builder.UseSetting("Jwt:SigningKey", "integration-tests-signing-key-at-least-32-chars");
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await _dbContainer.DisposeAsync();
        await base.DisposeAsync();
    }
}
