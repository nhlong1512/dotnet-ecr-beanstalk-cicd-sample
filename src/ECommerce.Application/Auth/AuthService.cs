using ECommerce.Application.Abstractions;
using ECommerce.Application.Auth.Dtos;
using ECommerce.Application.Common.Exceptions;
using ECommerce.Domain.Entities;
using FluentValidation;

namespace ECommerce.Application.Auth;

public sealed class AuthService(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    ITokenRevocationStore tokenRevocationStore,
    IValidator<RegisterRequest> registerValidator,
    IValidator<LoginRequest> loginValidator) : IAuthService
{
    // Same message for "unknown email" and "wrong password" so the API doesn't reveal which emails are registered.
    private const string InvalidCredentialsMessage = "Invalid email or password.";

    public async Task<UserResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        await registerValidator.ValidateAndThrowAsync(request, cancellationToken);

        var email = User.NormalizeEmail(request.Email);

        // Friendly 409 for the common case; the unique index on Email still guards against two concurrent registrations.
        if (await userRepository.EmailExistsAsync(email, cancellationToken))
        {
            throw new ConflictException($"Email '{email}' is already registered.");
        }

        var user = User.Create(email, passwordHasher.Hash(request.Password));

        userRepository.Add(user);
        await userRepository.SaveChangesAsync(cancellationToken);

        return UserResponse.FromEntity(user);
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        await loginValidator.ValidateAndThrowAsync(request, cancellationToken);

        var user = await userRepository.GetByEmailAsync(User.NormalizeEmail(request.Email), cancellationToken);

        if (user is null || !passwordHasher.Verify(user.PasswordHash, request.Password))
        {
            throw new UnauthorizedException(InvalidCredentialsMessage);
        }

        var token = tokenService.CreateToken(user);

        return new LoginResponse(token.Token, "Bearer", token.ExpiresAtUtc);
    }

    public async Task<UserResponse> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        // The token can outlive the account (e.g. the user was deleted), so the lookup can still miss.
        var user = await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException(nameof(User), userId);

        return UserResponse.FromEntity(user);
    }

    public Task LogoutAsync(string tokenId, DateTime expiresAtUtc, CancellationToken cancellationToken = default)
    {
        // A JWT can't be "deleted" from the client, so logging out means remembering its id until it expires.
        return tokenRevocationStore.RevokeAsync(tokenId, expiresAtUtc, cancellationToken);
    }
}
