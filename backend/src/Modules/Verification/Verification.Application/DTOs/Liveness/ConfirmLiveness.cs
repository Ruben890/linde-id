namespace Verification.Application.DTOs.Liveness;

public sealed record ConfirmLiveness(Guid TenantId, Guid VerificationId, int AttemptNumber, bool? Passed);
