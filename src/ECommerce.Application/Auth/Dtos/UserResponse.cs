using ECommerce.Domain.Entities;

namespace ECommerce.Application.Auth.Dtos;

/// <summary>
/// Public view of a user. Never includes the password hash.
/// </summary>
public sealed record UserResponse(Guid Id, string Email, DateTime CreatedAtUtc)
{
    public static UserResponse FromEntity(User user) => new(user.Id, user.Email, user.CreatedAtUtc);
}
