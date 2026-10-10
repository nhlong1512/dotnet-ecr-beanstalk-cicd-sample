using ECommerce.Domain.Entities;
using FluentValidation;

namespace ECommerce.Application.Products.Validators;

/// <summary>
/// Product field rules shared by the create and update validators,
/// using the same limits as the <see cref="Product"/> entity.
/// </summary>
internal static class ProductRules
{
    public static IRuleBuilderOptions<T, string> ValidProductName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty()
            .MaximumLength(Product.NameMaxLength);

    public static IRuleBuilderOptions<T, string?> ValidProductDescription<T>(this IRuleBuilder<T, string?> rule) =>
        rule.MaximumLength(Product.DescriptionMaxLength);

    public static IRuleBuilderOptions<T, string> ValidProductImageUrl<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty()
            .MaximumLength(Product.ImageUrlMaxLength)
            .Must(BeHttpUrl).WithMessage("'{PropertyName}' must be a valid http(s) URL.");

    public static IRuleBuilderOptions<T, decimal> ValidProductPrice<T>(this IRuleBuilder<T, decimal> rule) =>
        rule.GreaterThanOrEqualTo(0)
            // Matches the decimal(18,2) column so prices are never silently rounded.
            .PrecisionScale(18, 2, ignoreTrailingZeros: true);

    private static bool BeHttpUrl(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
