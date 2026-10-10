namespace ECommerce.Infrastructure.Authentication;

/// <summary>
/// JWT settings bound from the "Jwt" configuration section. Shared by token creation (here)
/// and token validation (JWT Bearer setup in the WebApi), so both always agree.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    // HMAC-SHA256 needs a key of at least 256 bits.
    public const int MinSigningKeyLength = 32;

    public string Issuer { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;
    public string SigningKey { get; init; } = string.Empty;
    public int ExpiryMinutes { get; init; } = 60;
}
