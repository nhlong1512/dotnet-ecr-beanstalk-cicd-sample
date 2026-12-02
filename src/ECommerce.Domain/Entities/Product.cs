using ECommerce.Domain.Exceptions;

namespace ECommerce.Domain.Entities;

/// <summary>
/// A product that can be listed and sold.
/// State can only change through <see cref="Create"/>, <see cref="Update"/> and <see cref="Delete"/>,
/// so a Product instance is always valid.
/// Deleting is soft: the row stays in the database with <see cref="IsDeleted"/> set,
/// so order history and audits can still reference it.
/// </summary>
public sealed class Product
{
    // Shared with the EF Core configuration so the DB constraints match the domain rules.
    public const int NameMaxLength = 200;
    public const int DescriptionMaxLength = 2000;
    public const int ImageUrlMaxLength = 2048;

    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public string ImageUrl { get; private set; } = null!;
    public decimal Price { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAtUtc { get; private set; }

    // Required by EF Core to materialize entities from the database.
    private Product() { }

    public static Product Create(string name, string? description, string imageUrl, decimal price)
    {
        var product = new Product
        {
            Id = Guid.NewGuid(),
            CreatedAtUtc = DateTime.UtcNow
        };
        product.SetDetails(name, description, imageUrl, price);
        return product;
    }

    public void Update(string name, string? description, string imageUrl, decimal price)
    {
        SetDetails(name, description, imageUrl, price);
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Delete()
    {
        // Idempotent so a repeated delete keeps the original deletion time.
        if (IsDeleted)
        {
            return;
        }

        IsDeleted = true;
        DeletedAtUtc = DateTime.UtcNow;
    }

    private void SetDetails(string name, string? description, string imageUrl, decimal price)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Product name is required.");
        }

        if (name.Trim().Length > NameMaxLength)
        {
            throw new DomainException($"Product name must not exceed {NameMaxLength} characters.");
        }

        if (description is not null && description.Length > DescriptionMaxLength)
        {
            throw new DomainException($"Product description must not exceed {DescriptionMaxLength} characters.");
        }

        if (string.IsNullOrWhiteSpace(imageUrl)
            || imageUrl.Length > ImageUrlMaxLength
            || !Uri.TryCreate(imageUrl, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new DomainException("Product image URL must be a valid http(s) URL.");
        }

        if (price < 0)
        {
            throw new DomainException("Product price must not be negative.");
        }

        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        ImageUrl = imageUrl;
        Price = price;
    }
}
