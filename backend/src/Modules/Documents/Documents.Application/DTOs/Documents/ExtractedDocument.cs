using Commons.Contracts.Documents.Enums;
using Documents.Domain.Enums;

namespace Documents.Application.DTOs.Documents;

// No generated ToString: this object contains transient personal data.
public sealed class ExtractedDocument
{
    public ExtractionStatus Status { get; init; }
    public DocumentFailureReason? Reason { get; init; }
    public bool RequiresIssuerReviewForCompositeMismatch { get; init; }
    public DocumentKind Kind { get; init; }
    public string Country { get; init; } = string.Empty;
    public string? DocumentNumber { get; init; }
    private string? names;
    public string? Names { get => names; init => names = value; }
    public string? PrintedNames { get; init; }
    public bool GivenNamesTruncated { get; private set; }
    public string? Nationality { get; init; }
    public string? FrontTag { get; init; }
    public DocumentSide Side { get; init; }
    public string? NationalIdentifier { get; init; }
    public string? BirthDateCode { get; init; }
    public string? ExpiryDateCode { get; init; }

    internal ExtractedDocument WithConfirmedTruncatedNames(string value)
    {
        var copy = (ExtractedDocument)MemberwiseClone();
        copy.names = value;
        copy.GivenNamesTruncated = true;
        return copy;
    }
}
