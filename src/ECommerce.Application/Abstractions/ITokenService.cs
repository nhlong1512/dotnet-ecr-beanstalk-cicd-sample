using ECommerce.Domain.Entities;

namespace ECommerce.Application.Abstractions;

/// <summary>
/// Issues access tokens for authenticated users. The token format (JWT) and signing keys live in Infrastructure.
/// </summary>
public interface ITokenService
{
    AccessToken CreateToken(User user);
}

/// <param name="Token">The encoded token the client sends in the Authorization header.</param>
/// <param name="ExpiresAtUtc">When the token stops being accepted.</param>
public sealed record AccessToken(string Token, DateTime ExpiresAtUtc);
