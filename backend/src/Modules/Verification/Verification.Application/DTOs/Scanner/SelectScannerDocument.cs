using Verification.Domain.Enums.Scanner;

namespace Verification.Application.DTOs.Scanner;

public sealed record SelectScannerDocument(Guid TenantId, Guid VerificationId, Guid CorrelationId,
    ScannerDocumentProfile DocumentProfile, string? DocumentNumber = null)
{
    public override string ToString() => "SelectScannerDocument [REDACTED]";
}
