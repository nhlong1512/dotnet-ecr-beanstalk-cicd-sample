using System.Net;
using System.Net.Http.Json;
using ECommerce.Application.Common;
using ECommerce.Application.Products.Dtos;
using ECommerce.IntegrationTests.Common;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.IntegrationTests.Products;

public sealed class GetProductsTests(IntegrationTestWebFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetProducts_ReturnsAllProductsOrderedByName()
    {
        var expectedCount = await DbContext.Products.CountAsync();

        var response = await Client.GetAsync("/api/products");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<PagedResponse<ProductResponse>>();
        Assert.NotNull(body);
        Assert.Equal(expectedCount, body.TotalCount);
        Assert.Equal(1, body.Page);
        Assert.Equal(body.Items.Select(p => p.Name).Order(StringComparer.OrdinalIgnoreCase), body.Items.Select(p => p.Name));
    }

    [Fact]
    public async Task GetProducts_WithSearch_ReturnsOnlyMatchingNames()
    {
        // Lower-case search must still match "Wireless Mouse" (SQL Server's default collation is case-insensitive).
        var response = await Client.GetAsync("/api/products?search=mouse");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<PagedResponse<ProductResponse>>();
        Assert.NotNull(body);
        var product = Assert.Single(body.Items);
        Assert.Equal("Wireless Mouse", product.Name);
        Assert.Equal(1, body.TotalCount);
    }

    [Fact]
    public async Task GetProducts_WithPageSize_ReturnsOnePage()
    {
        var response = await Client.GetAsync("/api/products?page=2&pageSize=2");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<PagedResponse<ProductResponse>>();
        Assert.NotNull(body);
        Assert.Equal(2, body.Items.Count);
        Assert.Equal(5, body.TotalCount);
        Assert.Equal(3, body.TotalPages);
    }
}
