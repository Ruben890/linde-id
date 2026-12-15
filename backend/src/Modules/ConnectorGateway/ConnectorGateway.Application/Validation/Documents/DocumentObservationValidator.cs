using Commons.Contracts.Connector.V1;
using FluentValidation;

namespace ConnectorGateway.Application.Validation.Documents;

public sealed class DocumentObservationValidator : AbstractValidator<DocumentScanned>
{
    public DocumentObservationValidator()
    {
        RuleFor(value => value.EventId).Must(IsIdentifier);
        RuleFor(value => value.TenantId).Must(IsIdentifier);
        RuleFor(value => value.VerificationId).Must(IsIdentifier);
        RuleFor(value => value.CorrelationId).Must(IsIdentifier);
        RuleFor(value => value.CaptureId).Must(IsIdentifier);
        RuleFor(value => value.AttemptNumber).InclusiveBetween(1U, (uint)int.MaxValue);
        RuleFor(value => value.DocumentType).IsInEnum();
        RuleFor(value => value.Identity).NotNull();
        RuleFor(value => value.GivenNamesTruncated).Must((document, truncated) => !truncated ||
            (document.DocumentType == DocumentType.NationalId &&
                !string.IsNullOrWhiteSpace(document.Identity?.GivenNames) &&
                !string.IsNullOrWhiteSpace(document.Identity?.FamilyNames)));
        RuleFor(value => value.IssuingCountryAlpha3).Must(value => value.Length == 3 && value.All(char.IsAsciiLetterUpper));
        RuleFor(value => value.ExtractionVersion).NotEmpty().MaximumLength(100);
        RuleFor(value => value.DocumentNumber).MaximumLength(100);
        RuleFor(value => value.LayoutVersion).MaximumLength(64);
        RuleFor(value => value.Tags.Count).LessThanOrEqualTo(32);
        RuleForEach(value => value.Tags).Must(value => value.Length is > 0 and <= 64 &&
            value.All(character => char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character) || character is '.' or '-' or '_' or ':'));
        RuleFor(value => value).Must(value => value.CalculateSize() <= 32768);
        RuleFor(value => value.OccurredAtUnixMs).GreaterThan(0);
    }

    private static bool IsIdentifier(string value) => Guid.TryParse(value, out var id) && id != Guid.Empty;
}
