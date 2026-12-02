using ECommerce.Application.Abstractions;
using ECommerce.Application.Common;
using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.Products.Dtos;
using ECommerce.Domain.Entities;
using FluentValidation;

namespace ECommerce.Application.Products;

public sealed class ProductService(
    IProductRepository repository,
    IValidator<CreateProductRequest> createValidator,
    IValidator<UpdateProductRequest> updateValidator) : IProductService
{
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 100;

    public async Task<PagedResponse<ProductResponse>> ListAsync(
        string? search, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        // Clamp instead of rejecting so a bad query string still returns a sensible page.
        page = Math.Max(page, 1);
        pageSize = pageSize <= 0 ? DefaultPageSize : Math.Min(pageSize, MaxPageSize);

        var (items, totalCount) = await repository.ListAsync(search?.Trim(), page, pageSize, cancellationToken);

        return new PagedResponse<ProductResponse>(
            items.Select(ProductResponse.FromEntity).ToList(),
            page,
            pageSize,
            totalCount);
    }

    public async Task<ProductResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await GetExistingAsync(id, cancellationToken);
        return ProductResponse.FromEntity(product);
    }

    public async Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        // Throws ValidationException with every failing field; the API maps it to 400.
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var product = Product.Create(request.Name, request.Description, request.ImageUrl, request.Price);

        repository.Add(product);
        await repository.SaveChangesAsync(cancellationToken);

        return ProductResponse.FromEntity(product);
    }

    public async Task<ProductResponse> UpdateAsync(Guid id, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);

        var product = await GetExistingAsync(id, cancellationToken);

        // The entity is tracked, so changing it and saving is enough; no repository Update() needed.
        product.Update(request.Name, request.Description, request.ImageUrl, request.Price);
        await repository.SaveChangesAsync(cancellationToken);

        return ProductResponse.FromEntity(product);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await GetExistingAsync(id, cancellationToken);

        // Soft delete: flag the tracked entity; the query filter hides it from now on.
        product.Delete();
        await repository.SaveChangesAsync(cancellationToken);
    }

    private async Task<Product> GetExistingAsync(Guid id, CancellationToken cancellationToken) =>
        await repository.GetByIdAsync(id, cancellationToken)
        ?? throw new NotFoundException(nameof(Product), id);
}
