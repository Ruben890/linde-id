using Verification.Domain.Enums.Scanner;

namespace Verification.Application.DTOs.Scanner;

public sealed record ScannerCredential(Guid VerificationId, string Secret, DateTimeOffset ExpiresAt,
    ScannerDocumentProfile? DocumentProfile = null, bool DocumentNumberDeclared = false)
{
    public override string ToString() => "ScannerCredential [REDACTED]";
}
