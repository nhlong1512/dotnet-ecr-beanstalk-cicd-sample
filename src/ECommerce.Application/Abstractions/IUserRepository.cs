using ECommerce.Domain.Entities;

namespace ECommerce.Application.Abstractions;

/// <summary>
/// Persistence contract for <see cref="User"/>.
/// Emails passed in are expected to be already normalized with <see cref="User.NormalizeEmail"/>.
/// </summary>
public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);

    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default);

    void Add(User user);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
