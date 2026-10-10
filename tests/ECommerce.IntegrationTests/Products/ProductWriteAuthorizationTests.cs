using System.Net;
using System.Net.Http.Json;
using ECommerce.Application.Products.Dtos;
using ECommerce.IntegrationTests.Common;

namespace ECommerce.IntegrationTests.Products;

public sealed class ProductWriteAuthorizationTests(IntegrationTestWebFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly CreateProductRequest NewProduct =
        new("Webcam", "1080p webcam", "https://picsum.photos/seed/webcam/600/400", 49.90m);

    [Fact]
    public async Task CreateProduct_WithoutToken_ReturnsUnauthorized()
    {
        var response = await Client.PostAsJsonAsync("/api/products", NewProduct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateProduct_WithToken_ReturnsCreatedAndStoresProduct()
    {
        var token = await LoginAsync();

        var response = await Client.SendAsync(WithBearer(HttpMethod.Post, "/api/products", token, NewProduct));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<ProductResponse>();
        Assert.NotNull(created);
        Assert.Equal($"/api/products/{created.Id}", response.Headers.Location?.AbsolutePath);
        // Checked straight in the database, not through the API.
        Assert.NotNull(await DbContext.Products.FindAsync(created.Id));
    }
}
