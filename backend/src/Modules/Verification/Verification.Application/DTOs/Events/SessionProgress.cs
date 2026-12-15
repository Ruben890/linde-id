using Commons.Contracts.Documents.Enums;
using Verification.Domain.Enums.Captures;
namespace Verification.Application.DTOs.Events;

public sealed record SessionProgress(long Sequence, string EventType, Guid VerificationId, long Version,
    Guid? CaptureId, CaptureSide? Side, CaptureAction Action, int AttemptNumber, DocumentFailureReason? Reason = null);
