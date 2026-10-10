namespace ECommerce.Application.Abstractions;

/// <summary>
/// Hashes and verifies passwords. The algorithm is an Infrastructure detail,
/// so the plain-text password never reaches the Domain or the database.
/// </summary>
public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string passwordHash, string password);
}
