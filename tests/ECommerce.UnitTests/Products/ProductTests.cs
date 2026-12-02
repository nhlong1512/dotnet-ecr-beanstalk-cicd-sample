using ECommerce.Domain.Entities;

namespace ECommerce.UnitTests.Products;

public sealed class ProductTests
{
    [Fact]
    public void Create_StartsNotDeleted()
    {
        var product = Product.Create("Mouse", null, "https://example.com/mouse.png", 5m);

        Assert.False(product.IsDeleted);
        Assert.Null(product.DeletedAtUtc);
    }

    [Fact]
    public void Delete_CalledTwice_KeepsOriginalDeletionTime()
    {
        var product = Product.Create("Mouse", null, "https://example.com/mouse.png", 5m);

        product.Delete();
        var firstDeletedAt = product.DeletedAtUtc;
        product.Delete();

        Assert.True(product.IsDeleted);
        Assert.NotNull(firstDeletedAt);
        Assert.Equal(firstDeletedAt, product.DeletedAtUtc);
    }
}
