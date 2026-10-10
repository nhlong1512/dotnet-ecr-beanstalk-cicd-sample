namespace ECommerce.Application.Abstractions;

/// <summary>
/// Remembers access tokens that were logged out, so they are rejected before they expire on their own.
/// Tokens are identified by their "jti" (JWT ID) claim.
/// </summary>
public interface ITokenRevocationStore
{
    /// <param name="tokenId">The token's "jti" claim.</param>
    /// <param name="expiresAtUtc">When the token expires anyway; after that the entry is no longer needed.</param>
    Task RevokeAsync(string tokenId, DateTime expiresAtUtc, CancellationToken cancellationToken = default);

    Task<bool> IsRevokedAsync(string tokenId, CancellationToken cancellationToken = default);
}
