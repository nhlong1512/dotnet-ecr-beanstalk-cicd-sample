using ECommerce.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce.IntegrationTests.Common;

/// <summary>
/// Base class for integration tests: shares one <see cref="IntegrationTestWebFactory"/> (and its database container)
/// per test class, and gives each test an HTTP client plus direct database access for arranging or asserting data.
/// </summary>
public abstract class BaseIntegrationTest : IClassFixture<IntegrationTestWebFactory>, IDisposable
{
    private readonly IServiceScope _scope;

    protected BaseIntegrationTest(IntegrationTestWebFactory factory)
    {
        Client = factory.CreateClient();
        _scope = factory.Services.CreateScope();
        DbContext = _scope.ServiceProvider.GetRequiredService<AppDbContext>();
    }

    /// <summary>Calls the API in memory, through the full ASP.NET Core pipeline.</summary>
    protected HttpClient Client { get; }

    /// <summary>Reads or seeds data directly, bypassing the API.</summary>
    protected AppDbContext DbContext { get; }

    public void Dispose()
    {
        _scope.Dispose();
        Client.Dispose();
        GC.SuppressFinalize(this);
    }
}
