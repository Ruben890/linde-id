using FluentValidation;
using Verification.Domain.Enums.Scanner;
using Verification.Application.DTOs.Scanner;

namespace Verification.Application.Validation.Scanner;

public sealed class IssueScannerGrantValidator : AbstractValidator<IssueScannerGrant>
{
    public IssueScannerGrantValidator()
    {
        RuleFor(value => value.TenantId).NotEmpty();
        RuleFor(value => value.VerificationId).NotEmpty();
        RuleFor(value => value.CredentialId).NotEmpty();
        RuleFor(value => value.CorrelationId).NotEmpty();
        RuleFor(value => value.DocumentProfile).IsInEnum();
        RuleFor(value => value.ValidityMinutes).InclusiveBetween(1, 30);
        RuleFor(value => value.ValidityMinutes).Null().When(value => value.Kind != ScannerGrantKind.Pairing);
        RuleFor(value => value.Kind).IsInEnum();
        RuleFor(value => value.IdempotencyKey).NotEmpty().MaximumLength(128).Matches(@"\A[!-~]+\z");
    }
}
