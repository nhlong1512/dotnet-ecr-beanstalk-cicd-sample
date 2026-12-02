using System.Net.Mail;
using ECommerce.Domain.Exceptions;

namespace ECommerce.Domain.Entities;

/// <summary>
/// A registered account that can log in with email and password.
/// Only the password hash is stored; hashing happens outside the domain (see IPasswordHasher).
/// </summary>
public sealed class User
{
    // Shared with the EF Core configuration so the DB constraints match the domain rules.
    public const int EmailMaxLength = 256;
    public const int PasswordHashMaxLength = 512;

    public Guid Id { get; private set; }
    public string Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public DateTime CreatedAtUtc { get; private set; }

    // Required by EF Core to materialize entities from the database.
    private User() { }

    public static User Create(string email, string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("Password hash is required.");
        }

        if (passwordHash.Length > PasswordHashMaxLength)
        {
            throw new DomainException($"Password hash must not exceed {PasswordHashMaxLength} characters.");
        }

        return new User
        {
            Id = Guid.NewGuid(),
            Email = NormalizeEmail(email),
            PasswordHash = passwordHash,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Trims and lower-cases the email so "Bob@Mail.com " and "bob@mail.com" are the same account.
    /// Also used when looking a user up by email at login.
    /// </summary>
    public static string NormalizeEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new DomainException("Email is required.");
        }

        var normalized = email.Trim().ToLowerInvariant();

        if (normalized.Length > EmailMaxLength)
        {
            throw new DomainException($"Email must not exceed {EmailMaxLength} characters.");
        }
        // MailAddress also accepts "Name <a@b.com>", so require the parsed address to be the whole input.
        if (!MailAddress.TryCreate(normalized, out var address) || address.Address != normalized)
        {
            throw new DomainException("Email is not a valid email address.");
        }

        return normalized;
    }
}
