using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ECommerce.Application.Auth.Dtos;
using ECommerce.Application.Common;
using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.Products;
using ECommerce.Application.Products.Dtos;
using ECommerce.Domain.Entities;
using ECommerce.Infrastructure.Persistence.Repositories;
using ECommerce.IntegrationTests.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce.IntegrationTests.ErrorHandling;

/// <summary>
/// Every error, whether thrown by our code or produced by the framework, comes back as RFC 9457 ProblemDetails
/// with a machine-readable "code", the request "instance" and a "traceId".
/// </summary>
public sealed class ErrorResponseTests(IntegrationTestWebFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task UnknownProduct_Returns404_WithCodeTraceIdAndInstance()
    {
        var id = Guid.NewGuid();

        var response = await Client.GetAsync($"/api/products/{id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await ReadProblemAsync(response);
        Assert.Equal("NOT_FOUND", Code(problem));
        Assert.Contains(id.ToString(), problem.Detail);
        Assert.Equal($"GET /api/products/{id}", problem.Instance);
        Assert.True(problem.Extensions.ContainsKey("traceId"));
    }

    [Fact]
    public async Task InvalidProduct_Returns400_WithCamelCaseFieldErrors()
    {
        var token = await LoginAsync();
        var invalid = new CreateProductRequest("", null, "ftp://not-http", -1m);

        var response = await Client.SendAsync(WithBearer(HttpMethod.Post, "/api/products", token, invalid));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Equal("VALIDATION_FAILED", Code(problem!));
        Assert.Equal(["imageUrl", "name", "price"], problem!.Errors.Keys.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task MalformedJson_Returns400_WithValidationCode()
    {
        // Rejected by [ApiController] model binding before our code runs; still gets the shared shape and code.
        var body = new StringContent("{\"email\":", Encoding.UTF8, "application/json");

        var response = await Client.PostAsync("/api/auth/login", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await ReadProblemAsync(response);
        Assert.Equal("VALIDATION_FAILED", Code(problem));
        Assert.Equal("POST /api/auth/login", problem.Instance);
    }

    [Fact]
    public async Task WrongPassword_Returns401ProblemDetails()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest(TestUsers.SeedEmail, "wrong-password"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var problem = await ReadProblemAsync(response);
        Assert.Equal("UNAUTHORIZED", Code(problem));
        Assert.Equal("Invalid email or password.", problem.Detail);
    }

    [Fact]
    public async Task MissingToken_Returns401WithProblemDetailsBody()
    {
        // Produced by the JWT middleware (no exception involved); UseStatusCodePages adds the body.
        var response = await Client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("UNAUTHORIZED", Code(await ReadProblemAsync(response)));
    }

    [Fact]
    public async Task UnknownRoute_Returns404WithProblemDetailsBody()
    {
        var response = await Client.GetAsync("/api/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("NOT_FOUND", Code(await ReadProblemAsync(response)));
    }

    [Fact]
    public async Task DuplicateEmail_Returns409ProblemDetails()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest(TestUsers.SeedEmail, "Secret123"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("CONFLICT", Code(await ReadProblemAsync(response)));
    }

    [Fact]
    public async Task UnexpectedException_Returns500_WithoutLeakingDetails()
    {
        // Swap in a service that fails like a bug or a broken dependency would.
        using var failingFactory = Factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddScoped<IProductService, ThrowingProductService>()));
        using var client = failingFactory.CreateClient();

        var response = await client.GetAsync("/api/products");
        var raw = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("INTERNAL_ERROR", Code(JsonSerializer.Deserialize<ProblemDetails>(raw)!));
        Assert.DoesNotContain(ThrowingProductService.SecretMessage, raw);
        Assert.DoesNotContain("   at ", raw); // no stack trace
    }

    [Fact]
    public async Task UniqueIndexViolation_IsReportedAsConflict()
    {
        // Simulates the race the EmailExistsAsync check can't catch: the insert reaches the database
        // with an email that already exists, and IX_Users_Email rejects it.
        var repository = new UserRepository(DbContext);
        repository.Add(User.Create(TestUsers.SeedEmail, "irrelevant-hash"));

        await Assert.ThrowsAsync<ConflictException>(() => repository.SaveChangesAsync());
    }

    private static async Task<ProblemDetails> ReadProblemAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ProblemDetails>())!;

    private static string? Code(ProblemDetails problem) =>
        problem.Extensions.TryGetValue("code", out var code) ? code?.ToString() : null;

    private sealed class ThrowingProductService : IProductService
    {
        public const string SecretMessage = "Connection to db-prod-01 failed for user sa";

        private static Exception Failure() => new InvalidOperationException(SecretMessage);

        public Task<PagedResponse<ProductResponse>> ListAsync(
            string? search, int page, int pageSize, CancellationToken cancellationToken = default) => throw Failure();

        public Task<ProductResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            throw Failure();

        public Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default) =>
            throw Failure();

        public Task<ProductResponse> UpdateAsync(
            Guid id, UpdateProductRequest request, CancellationToken cancellationToken = default) => throw Failure();

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default) => throw Failure();
    }
}
