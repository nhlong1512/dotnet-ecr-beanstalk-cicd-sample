using ECommerce.Application.Auth.Dtos;

namespace ECommerce.Application.Auth;

public interface IAuthService
{
    Task<UserResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);

    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);

    /// <summary>Returns the user identified by the authenticated token.</summary>
    Task<UserResponse> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Revokes the access token used for the current request.</summary>
    /// <param name="tokenId">The token's "jti" claim.</param>
    /// <param name="expiresAtUtc">The token's expiry ("exp" claim).</param>
    Task LogoutAsync(string tokenId, DateTime expiresAtUtc, CancellationToken cancellationToken = default);
}
