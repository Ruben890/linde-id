namespace Documents.Domain.Enums;

public enum DocumentValidationOutcome
{
    OcrInconclusive,
    IssuerNotVerified,
    Unavailable,
    Cancelled,
    VerifiedAgainstSource,
    NotValid
}
