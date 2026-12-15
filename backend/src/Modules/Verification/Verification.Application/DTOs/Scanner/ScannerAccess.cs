namespace Verification.Application.DTOs.Scanner;

public sealed record ScannerAccess(Guid TenantId, Guid VerificationId, Guid CredentialId, DateTimeOffset ExpiresAt);
