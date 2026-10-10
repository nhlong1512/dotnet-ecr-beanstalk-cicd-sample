using System.Net;
using System.Net.Http.Json;
using ECommerce.Application.Auth.Dtos;
using ECommerce.IntegrationTests.Common;

namespace ECommerce.IntegrationTests.Auth;

public sealed class AuthEndpointsTests(IntegrationTestWebFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Login_WithSeededUser_ReturnsBearerToken()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest(TestUsers.SeedEmail, TestUsers.SeedPassword));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body.AccessToken));
        Assert.Equal("Bearer", body.TokenType);
        Assert.True(body.ExpiresAtUtc > DateTime.UtcNow);
    }

    [Fact]
    public async Task Me_WithToken_ReturnsTheLoggedInUser()
    {
        var token = await LoginAsync();

        var response = await Client.SendAsync(WithBearer(HttpMethod.Get, "/api/auth/me", token));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.Content.ReadFromJsonAsync<UserResponse>();
        Assert.Equal(TestUsers.SeedEmail, user!.Email);
    }

    [Fact]
    public async Task Me_WithoutToken_ReturnsUnauthorized()
    {
        var response = await Client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_RevokesTokenImmediately_ButNotOtherSessions()
    {
        var loggedOutToken = await LoginAsync();
        var otherSessionToken = await LoginAsync();

        var logout = await Client.SendAsync(WithBearer(HttpMethod.Post, "/api/auth/logout", loggedOutToken));
        var meWithLoggedOutToken = await Client.SendAsync(WithBearer(HttpMethod.Get, "/api/auth/me", loggedOutToken));
        var meWithOtherSession = await Client.SendAsync(WithBearer(HttpMethod.Get, "/api/auth/me", otherSessionToken));

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, meWithLoggedOutToken.StatusCode);
        Assert.Equal(HttpStatusCode.OK, meWithOtherSession.StatusCode);
    }

    [Fact]
    public async Task Register_ThenLogin_WithTheNewAccount_Succeeds()
    {
        // Unique per run: tests in this class share one database.
        var email = $"user-{Guid.NewGuid():N}@example.com";

        var register = await Client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, "Secret123"));
        var token = await LoginAsync(email, "Secret123");
        var me = await Client.SendAsync(WithBearer(HttpMethod.Get, "/api/auth/me", token));

        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        Assert.Equal(email, (await me.Content.ReadFromJsonAsync<UserResponse>())!.Email);
    }
}
