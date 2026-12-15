using Auth.Application.DTOs.Authentication;
using FluentValidation;

namespace Auth.Application.Validation.Authentication;

public sealed class RecoveryValidator : AbstractValidator<RecoveryRequest>
{
    public RecoveryValidator()
    {
        RuleFor(request => request.NewPassword).NotEmpty().Length(12, 128);
    }
}
