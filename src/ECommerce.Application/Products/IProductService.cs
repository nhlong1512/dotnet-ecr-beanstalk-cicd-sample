using ECommerce.Application.Common;
using ECommerce.Application.Products.Dtos;

namespace ECommerce.Application.Products;

public interface IProductService
{
    Task<PagedResponse<ProductResponse>> ListAsync(
        string? search, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<ProductResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default);

    Task<ProductResponse> UpdateAsync(Guid id, UpdateProductRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
