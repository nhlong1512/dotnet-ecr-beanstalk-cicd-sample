using ECommerce.Application.Abstractions;
using ECommerce.Application.Auth;
using ECommerce.Application.Auth.Dtos;
using ECommerce.Application.Auth.Validators;
using ECommerce.Application.Common.Exceptions;
using ECommerce.Domain.Entities;
using FluentValidation;
using NSubstitute;

namespace ECommerce.UnitTests.Auth;

public sealed class AuthServiceTests
{
    private const string Password = "Secret123";
    private const string PasswordHash = "hashed-password";

    // Every collaborator that touches storage, crypto or token signing is faked; validators are real (pure rules).
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly IPasswordHasher _passwordHasher = Substitute.For<IPasswordHasher>();
    private readonly ITokenService _tokenService = Substitute.For<ITokenService>();
    private readonly ITokenRevocationStore _tokenRevocationStore = Substitute.For<ITokenRevocationStore>();
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _passwordHasher.Hash(Password).Returns(PasswordHash);

        _service = new AuthService(
            _userRepository,
            _passwordHasher,
            _tokenService,
            _tokenRevocationStore,
            new RegisterRequestValidator(),
            new LoginRequestValidator());
    }

    [Fact]
    public async Task RegisterAsync_WithNewEmail_StoresNormalizedEmailAndHashedPassword()
    {
        var response = await _service.RegisterAsync(new RegisterRequest("  Bob@Example.COM ", Password));

        Assert.Equal("bob@example.com", response.Email);
        _userRepository.Received(1).Add(Arg.Is<User>(u =>
            u.Email == "bob@example.com" && u.PasswordHash == PasswordHash));
        await _userRepository.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RegisterAsync_WithExistingEmail_ThrowsConflictAndSavesNothing()
    {
        _userRepository.EmailExistsAsync("bob@example.com", Arg.Any<CancellationToken>()).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _service.RegisterAsync(new RegisterRequest("bob@example.com", Password)));

        _userRepository.DidNotReceive().Add(Arg.Any<User>());
        await _userRepository.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RegisterAsync_WithInvalidEmailAndShortPassword_ThrowsValidationException()
    {
        var exception = await Assert.ThrowsAsync<ValidationException>(() =>
            _service.RegisterAsync(new RegisterRequest("not-an-email", "123")));

        Assert.Contains(exception.Errors, e => e.PropertyName == nameof(RegisterRequest.Email));
        Assert.Contains(exception.Errors, e => e.PropertyName == nameof(RegisterRequest.Password));
        _passwordHasher.DidNotReceive().Hash(Arg.Any<string>());
    }

    [Fact]
    public async Task LoginAsync_WithCorrectCredentials_ReturnsBearerToken()
    {
        var user = User.Create("bob@example.com", PasswordHash);
        var expiresAtUtc = DateTime.UtcNow.AddHours(1);
        _userRepository.GetByEmailAsync("bob@example.com", Arg.Any<CancellationToken>()).Returns(user);
        _passwordHasher.Verify(PasswordHash, Password).Returns(true);
        _tokenService.CreateToken(user).Returns(new AccessToken("jwt-token", expiresAtUtc));

        // Email is matched after normalization, so case and surrounding spaces don't matter.
        var response = await _service.LoginAsync(new LoginRequest(" BOB@example.com ", Password));

        Assert.Equal("jwt-token", response.AccessToken);
        Assert.Equal("Bearer", response.TokenType);
        Assert.Equal(expiresAtUtc, response.ExpiresAtUtc);
    }

    [Fact]
    public async Task LoginAsync_WithUnknownEmailOrWrongPassword_ThrowsSameUnauthorizedError()
    {
        var user = User.Create("bob@example.com", PasswordHash);
        _userRepository.GetByEmailAsync("bob@example.com", Arg.Any<CancellationToken>()).Returns(user);
        _passwordHasher.Verify(PasswordHash, "wrong-password").Returns(false);

        var wrongPassword = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _service.LoginAsync(new LoginRequest("bob@example.com", "wrong-password")));
        var unknownEmail = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _service.LoginAsync(new LoginRequest("nobody@example.com", Password)));

        // Identical messages, so the API doesn't reveal which emails are registered.
        Assert.Equal(wrongPassword.Message, unknownEmail.Message);
        _tokenService.DidNotReceive().CreateToken(Arg.Any<User>());
    }

    [Fact]
    public async Task GetCurrentUserAsync_WhenUserExists_ReturnsUserWithoutPasswordHash()
    {
        var user = User.Create("bob@example.com", PasswordHash);
        _userRepository.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        var response = await _service.GetCurrentUserAsync(user.Id);

        Assert.Equal(user.Id, response.Id);
        Assert.Equal("bob@example.com", response.Email);
        Assert.DoesNotContain(typeof(UserResponse).GetProperties(), p => p.Name.Contains("Password"));
    }

    [Fact]
    public async Task GetCurrentUserAsync_WhenUserNoLongerExists_ThrowsNotFoundException()
    {
        var id = Guid.NewGuid();
        _userRepository.GetByIdAsync(id, Arg.Any<CancellationToken>()).Returns((User?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetCurrentUserAsync(id));
    }

    [Fact]
    public async Task LogoutAsync_RevokesTheTokenUntilItExpires()
    {
        var expiresAtUtc = DateTime.UtcNow.AddMinutes(30);

        await _service.LogoutAsync("token-id", expiresAtUtc);

        await _tokenRevocationStore.Received(1).RevokeAsync("token-id", expiresAtUtc, Arg.Any<CancellationToken>());
    }
}
