using Verification.Domain.Enums.Captures;

namespace Verification.Application.DTOs.Events;

public sealed record CaptureEventPayload(Guid CaptureId, int AttemptNumber, Guid BlobId, QualityReason? Reason = null);
