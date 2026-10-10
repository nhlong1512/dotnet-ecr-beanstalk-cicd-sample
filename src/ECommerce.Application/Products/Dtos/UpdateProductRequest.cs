namespace ECommerce.Application.Products.Dtos;

public sealed record UpdateProductRequest(
    string Name,
    string? Description,
    string ImageUrl,
    decimal Price);
