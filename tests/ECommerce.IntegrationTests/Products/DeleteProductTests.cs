using System.Net;
using System.Net.Http.Json;
using ECommerce.Application.Common;
using ECommerce.Application.Products.Dtos;
using ECommerce.Domain.Entities;
using ECommerce.IntegrationTests.Common;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.IntegrationTests.Products;

public sealed class DeleteProductTests(IntegrationTestWebFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task DeleteProduct_SoftDeletesAndHidesItFromTheApi()
    {
        var product = Product.Create("Soft Delete Webcam", null, "https://picsum.photos/seed/webcam/600/400", 49.90m);
        DbContext.Products.Add(product);
        await DbContext.SaveChangesAsync();
        var token = await LoginAsync();

        var response = await Client.SendAsync(WithBearer(HttpMethod.Delete, $"/api/products/{product.Id}", token));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        // Gone from the API: single read, list, and a second delete all treat it as missing.
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync($"/api/products/{product.Id}")).StatusCode);
        var list = await Client.GetFromJsonAsync<PagedResponse<ProductResponse>>("/api/products?search=Soft Delete Webcam");
        Assert.NotNull(list);
        Assert.Empty(list.Items);
        var secondDelete = await Client.SendAsync(WithBearer(HttpMethod.Delete, $"/api/products/{product.Id}", token));
        Assert.Equal(HttpStatusCode.NotFound, secondDelete.StatusCode);

        // Still in the database, flagged as deleted.
        var stored = await DbContext.Products
            .IgnoreQueryFilters()
            .AsNoTracking()
            .SingleAsync(p => p.Id == product.Id);
        Assert.True(stored.IsDeleted);
        Assert.NotNull(stored.DeletedAtUtc);
    }
}
