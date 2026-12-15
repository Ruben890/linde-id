using System.Text.Json;
using Commons.Application.DTOs.Messaging;
using Commons.Application.Interfaces.Messaging;
using Commons.Contracts.Documents.Events;
using Commons.Contracts.Events;
using Commons.Infrastructure.Messaging.Serialization;
using Verification.Infrastructure.Messaging.DTOs;
using Verification.Infrastructure.Messaging.Enums;

namespace Verification.Infrastructure.Messaging.Serialization;

public sealed class DocumentOutcomeCodec : IEventDeserializer<DocumentProgressUpdate>
{
    public DecodedEvent<DocumentProgressUpdate> Deserialize(string json, EventPosition position)
    {
        if (position.Topic is not (DocumentEventTypes.Validated or DocumentEventTypes.PreviousValidated))
        {
            throw new JsonException();
        }
        var envelope = EventEnvelopeJson.Deserialize<DocumentValidationNotification>(json, position.Topic);
        var data = envelope.Payload;
        if (envelope.VerificationId is null || data.CaptureId == Guid.Empty || data.BlobId == Guid.Empty ||
            data.SourceEventId == Guid.Empty || data.AttemptNumber < 1 || !Enum.IsDefined(data.Outcome) || (data.Reason is not null && !Enum.IsDefined(data.Reason.Value)) ||
            position.Key != $"{envelope.TenantId:N}:{envelope.VerificationId:N}")
        {
            throw new JsonException();
        }
        var stage = data.Outcome switch
        {
            DocumentOutcome.NotValid or DocumentOutcome.OcrInconclusive => DocumentProgressStage.CompanyRejected,
            DocumentOutcome.VerifiedAgainstSource => DocumentProgressStage.CompanyMatched,
            _ => DocumentProgressStage.CompanyUnavailable
        };
        return new(new DocumentProgressUpdate(envelope.TenantId, envelope.VerificationId.Value, data.CaptureId,
            envelope.CorrelationId, data.AttemptNumber, stage, data.Reason), envelope.EventId, envelope.CorrelationId,
            envelope.TraceParent, envelope.VerificationId);
    }
}
