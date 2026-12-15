
namespace Documents.Application.DTOs.Events;

public sealed record DocumentWorkItem(Guid EventId, Guid TenantId, Guid VerificationId, Guid CorrelationId,
    string SchemaVersion, string EventType, DateTimeOffset OccurredAt, Guid CaptureId, int AttemptNumber,
    Guid BlobId, Guid? MessageId = null);
