using Commons.Contracts.Documents.Enums;
namespace Commons.Contracts.Documents.Events;

// Operational metadata only; never document fields, photos or issuer payloads.
public sealed record DocumentProgressUpdate(Guid TenantId, Guid VerificationId, Guid CaptureId,
    Guid CorrelationId, int AttemptNumber, DocumentProgressStage Stage, DocumentFailureReason? Reason = null);
