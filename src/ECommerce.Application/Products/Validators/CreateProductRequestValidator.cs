using ECommerce.Application.Products.Dtos;
using FluentValidation;

namespace ECommerce.Application.Products.Validators;

public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator()
    {
        RuleFor(x => x.Name).ValidProductName();
        RuleFor(x => x.Description).ValidProductDescription();
        RuleFor(x => x.ImageUrl).ValidProductImageUrl();
        RuleFor(x => x.Price).ValidProductPrice();
    }
}
