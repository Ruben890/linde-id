using FluentValidation;
using Verification.Application.DTOs.Liveness;

namespace Verification.Application.Validation.Liveness;

public sealed class ConfirmLivenessValidator : AbstractValidator<ConfirmLiveness>
{
    public ConfirmLivenessValidator()
    {
        RuleFor(value => value.TenantId).NotEmpty();
        RuleFor(value => value.VerificationId).NotEmpty();
        RuleFor(value => value.AttemptNumber).GreaterThan(0);
        RuleFor(value => value.Passed).NotNull();
    }
}
