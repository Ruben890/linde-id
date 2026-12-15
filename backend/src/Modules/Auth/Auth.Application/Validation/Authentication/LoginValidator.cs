using Auth.Application.DTOs.Authentication;
using FluentValidation;

namespace Auth.Application.Validation.Authentication;

public sealed class LoginValidator : AbstractValidator<LoginRequest>
{
    public LoginValidator()
    {
        RuleFor(value => value.Username).NotEmpty().MaximumLength(100);
        RuleFor(value => value.Password).NotEmpty().MaximumLength(128);
    }
}
