using Commons.Contracts.Documents.Enums;
using System.Text.Json.Serialization;
using Verification.Infrastructure.Messaging.Enums;

namespace Verification.Infrastructure.Messaging.DTOs;

public sealed record DocumentValidationNotification(Guid CaptureId, int AttemptNumber, Guid BlobId,
    Guid SourceEventId, string Extraction, string Delivery, [property: JsonRequired] DocumentOutcome Outcome, DocumentFailureReason? Reason = null);
