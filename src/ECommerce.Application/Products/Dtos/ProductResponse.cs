using ECommerce.Domain.Entities;

namespace ECommerce.Application.Products.Dtos;

public sealed record ProductResponse(
    Guid Id,
    string Name,
    string? Description,
    string ImageUrl,
    decimal Price,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc)
{
    // Manual mapping keeps the conversion explicit; no AutoMapper needed for one entity.
    public static ProductResponse FromEntity(Product product) => new(
        product.Id,
        product.Name,
        product.Description,
        product.ImageUrl,
        product.Price,
        product.CreatedAtUtc,
        product.UpdatedAtUtc);
}
