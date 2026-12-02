using ECommerce.Application.Products.Dtos;
using FluentValidation;

namespace ECommerce.Application.Products.Validators;

public sealed class UpdateProductRequestValidator : AbstractValidator<UpdateProductRequest>
{
    public UpdateProductRequestValidator()
    {
        RuleFor(x => x.Name).ValidProductName();
        RuleFor(x => x.Description).ValidProductDescription();
        RuleFor(x => x.ImageUrl).ValidProductImageUrl();
        RuleFor(x => x.Price).ValidProductPrice();
    }
}
