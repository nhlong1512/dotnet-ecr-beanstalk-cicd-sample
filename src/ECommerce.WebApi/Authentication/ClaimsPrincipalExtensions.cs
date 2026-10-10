using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace ECommerce.WebApi.Authentication;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Reads the user id from the "sub" claim of an authenticated request.
    /// </summary>
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var subject = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

        // Only reachable with a token we didn't issue ourselves, since every token we sign has a Guid "sub".
        return Guid.TryParse(subject, out var userId)
            ? userId
            : throw new InvalidOperationException("The authenticated token has no valid 'sub' claim.");
    }

    /// <summary>
    /// Reads the token's unique id from the "jti" claim of an authenticated request.
    /// </summary>
    public static string GetTokenId(this ClaimsPrincipal principal) =>
        principal.FindFirstValue(JwtRegisteredClaimNames.Jti)
        ?? throw new InvalidOperationException("The authenticated token has no 'jti' claim.");

    /// <summary>
    /// Reads the token's expiry from the "exp" claim (seconds since the Unix epoch).
    /// </summary>
    public static DateTime GetTokenExpiresAtUtc(this ClaimsPrincipal principal)
    {
        var expires = principal.FindFirstValue(JwtRegisteredClaimNames.Exp);

        return long.TryParse(expires, out var unixSeconds)
            ? DateTimeOffset.FromUnixTimeSeconds(unixSeconds).UtcDateTime
            : throw new InvalidOperationException("The authenticated token has no valid 'exp' claim.");
    }
}
