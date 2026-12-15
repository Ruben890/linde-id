using Commons.Contracts.Documents.Enums;
using Documents.Domain.Enums;

namespace Documents.Application.DTOs.Events;

public sealed record DocumentEventPayload(Guid CaptureId, int AttemptNumber, Guid BlobId, Guid? SourceEventId = null,
    ExtractionStatus? Extraction = null, DocumentDeliveryStatus? Delivery = null, DocumentValidationOutcome? Outcome = null, DocumentFailureReason? Reason = null);
