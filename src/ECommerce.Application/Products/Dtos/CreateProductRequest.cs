namespace ECommerce.Application.Products.Dtos;

public sealed record CreateProductRequest(
    string Name,
    string? Description,
    string ImageUrl,
    decimal Price);
