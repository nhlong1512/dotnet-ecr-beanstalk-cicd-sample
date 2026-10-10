using ECommerce.Application.Abstractions;
using ECommerce.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace ECommerce.Infrastructure.Authentication;

/// <summary>
/// Adapts ASP.NET Core Identity's battle-tested hasher (PBKDF2 with HMAC-SHA512, random salt, 100,000 iterations)
/// to the Application's <see cref="IPasswordHasher"/>, instead of hand-rolling cryptography.
/// </summary>
public sealed class PasswordHasher : IPasswordHasher
{
    // The hasher never reads the user object, so one shared instance and a null user are fine.
    private readonly PasswordHasher<User> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(null!, password);

    public bool Verify(string passwordHash, string password)
    {
        var result = _hasher.VerifyHashedPassword(null!, passwordHash, password);

        // SuccessRehashNeeded = correct password, but hashed with older settings; still a valid login.
        return result != PasswordVerificationResult.Failed;
    }
}
