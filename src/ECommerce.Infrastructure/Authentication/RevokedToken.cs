namespace ECommerce.Infrastructure.Authentication;

/// <summary>
/// A logged-out access token. Persistence-only: token revocation is a security concern of this layer,
/// not part of the e-commerce domain, so it has no Domain entity.
/// </summary>
public sealed class RevokedToken
{
    // A Guid string ("jti" claim is generated with Guid.NewGuid()).
    public const int TokenIdMaxLength = 64;

    public string TokenId { get; init; } = null!;
    public DateTime ExpiresAtUtc { get; init; }
    public DateTime RevokedAtUtc { get; init; }
}
