using FluentValidation;
using Verification.Application.DTOs.Scanner;

namespace Verification.Application.Validation.Scanner;

public sealed class SelectScannerDocumentValidator : AbstractValidator<SelectScannerDocument>
{
    public SelectScannerDocumentValidator()
    {
        RuleFor(value => value.TenantId).NotEmpty();
        RuleFor(value => value.VerificationId).NotEmpty();
        RuleFor(value => value.CorrelationId).NotEmpty();
        RuleFor(value => value.DocumentProfile).IsInEnum();
        RuleFor(value => value.DocumentNumber).MaximumLength(40);
    }
}
