using ECommerce.Domain.Entities;

namespace ECommerce.Application.Abstractions;

/// <summary>
/// Persistence contract for <see cref="Product"/>.
/// Application only depends on this interface; the EF Core implementation lives in Infrastructure.
/// </summary>
public interface IProductRepository
{
    Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns one page of products, optionally filtered by name, plus the total number of matches.
    /// </summary>
    /// <param name="search">Case-insensitive "name contains" filter; null or empty means no filter.</param>
    /// <param name="page">1-based page number.</param>
    /// <param name="pageSize">Number of items per page.</param>
    Task<(IReadOnlyList<Product> Items, int TotalCount)> ListAsync(
        string? search, int page, int pageSize, CancellationToken cancellationToken = default);

    void Add(Product product);

    void Remove(Product product);

    /// <summary>
    /// Persists all pending changes (adds, removes, and modifications to loaded products).
    /// </summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
