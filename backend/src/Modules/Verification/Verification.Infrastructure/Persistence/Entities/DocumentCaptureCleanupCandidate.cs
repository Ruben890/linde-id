namespace Verification.Infrastructure.Persistence.Entities;

public sealed record DocumentCaptureCleanupCandidate(Guid Id, Guid TenantId, Guid BlobId, bool CanMark);
