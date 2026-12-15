namespace Verification.Infrastructure.Messaging.Enums;

// ACL for the Documents v2 operational result; no extracted fields cross this boundary.
public enum DocumentOutcome
{
    OcrInconclusive,
    IssuerNotVerified,
    Unavailable,
    Cancelled,
    VerifiedAgainstSource,
    NotValid
}
