using Verification.Domain.Enums.Captures;
namespace Verification.Application.DTOs.Events;

public sealed record CaptureEvent(Guid EventId, Guid TenantId, Guid VerificationId, Guid CorrelationId,
    string SchemaVersion, string EventType, DateTimeOffset OccurredAt, Guid CaptureId, int AttemptNumber,
    Guid BlobId, QualityReason? Reason = null);
