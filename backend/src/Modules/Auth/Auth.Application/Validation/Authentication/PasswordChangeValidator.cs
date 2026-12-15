using Auth.Application.DTOs.Authentication;
using FluentValidation;

namespace Auth.Application.Validation.Authentication;

public sealed class PasswordChangeValidator : AbstractValidator<PasswordChangeRequest>
{
    public PasswordChangeValidator()
    {
        RuleFor(value => value.CurrentPassword).NotEmpty().MaximumLength(128);
        RuleFor(value => value.NewPassword).MinimumLength(12).MaximumLength(128).NotEqual(value => value.CurrentPassword);
    }
}
