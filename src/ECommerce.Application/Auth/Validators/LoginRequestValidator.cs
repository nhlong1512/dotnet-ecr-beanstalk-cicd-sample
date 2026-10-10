using ECommerce.Application.Auth.Dtos;
using FluentValidation;

namespace ECommerce.Application.Auth.Validators;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress();

        // Only require a value: repeating the registration rules here would hint at what a valid password looks like.
        RuleFor(x => x.Password)
            .NotEmpty();
    }
}
