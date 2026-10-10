namespace ECommerce.Infrastructure.Persistence.Seed;

/// <summary>
/// Demo account inserted by the AddUsers migration, so the API can be tried without registering first.
/// Login: demo@ecommerce.local / Demo@12345
/// </summary>
internal static class UserSeed
{
    private static readonly DateTime SeededAtUtc = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static readonly object[] Data =
    [
        new
        {
            Id = Guid.Parse("3c1d7a52-6f0e-4b8a-9d21-000000000001"),
            Email = "demo@ecommerce.local",
            // Pre-computed with ASP.NET Core Identity's PasswordHasher (PBKDF2) for "Demo@12345".
            // It must be a constant: a hash computed at runtime would change (random salt) and create a new migration every time.
            PasswordHash = "AQAAAAIAAYagAAAAEJrznsr4GIGHNoy2eG77Sp4OmBF7QtPKLhiBpagnA0EmoPnWOsfnvWkcDo53Z/gL5A==",
            CreatedAtUtc = SeededAtUtc
        }
    ];
}
