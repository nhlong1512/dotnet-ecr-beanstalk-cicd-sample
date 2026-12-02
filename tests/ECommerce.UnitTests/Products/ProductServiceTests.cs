using ECommerce.Application.Abstractions;
using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.Products;
using ECommerce.Application.Products.Dtos;
using ECommerce.Application.Products.Validators;
using ECommerce.Domain.Entities;
using FluentValidation;
using NSubstitute;

namespace ECommerce.UnitTests.Products;

public sealed class ProductServiceTests
{
    // Only the repository is faked; the validators are real because they are pure, in-memory rules.
    private readonly IProductRepository _repository = Substitute.For<IProductRepository>();
    private readonly ProductService _service;

    public ProductServiceTests()
    {
        _service = new ProductService(
            _repository,
            new CreateProductRequestValidator(),
            new UpdateProductRequestValidator());
    }

    [Fact]
    public async Task CreateAsync_WithValidRequest_AddsAndSavesProduct()
    {
        var request = new CreateProductRequest("Webcam", "1080p", "https://example.com/webcam.png", 49.90m);

        var response = await _service.CreateAsync(request);

        Assert.NotEqual(Guid.Empty, response.Id);
        Assert.Equal("Webcam", response.Name);
        Assert.Equal(49.90m, response.Price);
        _repository.Received(1).Add(Arg.Is<Product>(p => p.Id == response.Id && p.Name == "Webcam"));
        await _repository.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_WithInvalidRequest_ThrowsValidationExceptionAndSavesNothing()
    {
        var request = new CreateProductRequest("", null, "not-a-url", -1m);

        var exception = await Assert.ThrowsAsync<ValidationException>(() => _service.CreateAsync(request));

        Assert.Contains(exception.Errors, e => e.PropertyName == nameof(CreateProductRequest.Name));
        Assert.Contains(exception.Errors, e => e.PropertyName == nameof(CreateProductRequest.ImageUrl));
        Assert.Contains(exception.Errors, e => e.PropertyName == nameof(CreateProductRequest.Price));
        _repository.DidNotReceive().Add(Arg.Any<Product>());
        await _repository.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_WhenProductExists_UpdatesFieldsAndSaves()
    {
        var product = Product.Create("Old name", null, "https://example.com/old.png", 10m);
        _repository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);
        var request = new UpdateProductRequest("New name", "Now with a description", "https://example.com/new.png", 12.5m);

        var response = await _service.UpdateAsync(product.Id, request);

        Assert.Equal("New name", response.Name);
        Assert.Equal(12.5m, response.Price);
        Assert.NotNull(response.UpdatedAtUtc);
        await _repository.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_WhenProductDoesNotExist_ThrowsNotFoundException()
    {
        var id = Guid.NewGuid();
        _repository.GetByIdAsync(id, Arg.Any<CancellationToken>()).Returns((Product?)null);
        var request = new UpdateProductRequest("Name", null, "https://example.com/a.png", 1m);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateAsync(id, request));

        await _repository.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_WhenProductExists_SoftDeletesAndSaves()
    {
        var product = Product.Create("Mouse", null, "https://example.com/mouse.png", 5m);
        _repository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);

        await _service.DeleteAsync(product.Id);

        Assert.True(product.IsDeleted);
        Assert.NotNull(product.DeletedAtUtc);
        await _repository.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_WhenProductDoesNotExist_ThrowsNotFoundException()
    {
        var id = Guid.NewGuid();
        _repository.GetByIdAsync(id, Arg.Any<CancellationToken>()).Returns((Product?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(id));

        await _repository.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(0, 0, 1, ProductService.DefaultPageSize)]  // missing values fall back to defaults
    [InlineData(-3, 1000, 1, ProductService.MaxPageSize)]  // out-of-range values are clamped
    [InlineData(2, 20, 2, 20)]                             // valid values are kept
    public async Task ListAsync_NormalizesPaging(int page, int pageSize, int expectedPage, int expectedPageSize)
    {
        _repository.ListAsync(Arg.Any<string?>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns((Array.Empty<Product>(), 0));

        var response = await _service.ListAsync("  mouse  ", page, pageSize);

        Assert.Equal(expectedPage, response.Page);
        Assert.Equal(expectedPageSize, response.PageSize);
        await _repository.Received(1).ListAsync("mouse", expectedPage, expectedPageSize, Arg.Any<CancellationToken>());
    }
}
