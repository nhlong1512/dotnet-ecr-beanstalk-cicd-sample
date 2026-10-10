namespace ECommerce.Application.Auth.Dtos;

/// <param name="AccessToken">JWT to send as "Authorization: Bearer {AccessToken}".</param>
/// <param name="TokenType">Always "Bearer".</param>
/// <param name="ExpiresAtUtc">When the token stops being accepted.</param>
public sealed record LoginResponse(string AccessToken, string TokenType, DateTime ExpiresAtUtc);
