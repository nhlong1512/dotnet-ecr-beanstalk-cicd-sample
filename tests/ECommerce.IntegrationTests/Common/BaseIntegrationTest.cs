using System.Net.Http.Headers;
using System.Net.Http.Json;
using ECommerce.Application.Auth.Dtos;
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
        Factory = factory;
        Client = factory.CreateClient();
        _scope = factory.Services.CreateScope();
        DbContext = _scope.ServiceProvider.GetRequiredService<AppDbContext>();
    }

    /// <summary>The shared host; use WithWebHostBuilder on it to swap services for a single test.</summary>
    protected IntegrationTestWebFactory Factory { get; }

    /// <summary>Calls the API in memory, through the full ASP.NET Core pipeline.</summary>
    protected HttpClient Client { get; }

    /// <summary>Reads or seeds data directly, bypassing the API.</summary>
    protected AppDbContext DbContext { get; }

    /// <summary>Logs in through the real endpoint and returns the access token (the seeded demo user by default).</summary>
    protected async Task<string> LoginAsync(string email = TestUsers.SeedEmail, string password = TestUsers.SeedPassword)
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        return body!.AccessToken;
    }

    /// <summary>Builds a request carrying "Authorization: Bearer {token}" without changing the shared client.</summary>
    protected static HttpRequestMessage WithBearer(HttpMethod method, string url, string token, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return request;
    }

    public void Dispose()
    {
        _scope.Dispose();
        Client.Dispose();
        GC.SuppressFinalize(this);
    }
}
