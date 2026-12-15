using Verification.Domain.Enums.Scanner;

namespace Verification.Application.DTOs.Scanner;

public sealed record IssueScannerGrant(Guid TenantId, Guid VerificationId, Guid CredentialId,
    Guid CorrelationId, ScannerGrantKind Kind, string IdempotencyKey, ScannerDocumentProfile? DocumentProfile = null, int? ValidityMinutes = null);
