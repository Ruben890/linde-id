using System.Text.Json;
using Commons.Application.DTOs.Messaging;
using Commons.Application.Interfaces.Messaging;
using Commons.Contracts.Events;
using Commons.Infrastructure.Messaging.Serialization;
using Documents.Application.DTOs.Events;

namespace Documents.Infrastructure.Messaging.Serialization;

public sealed class DocumentEventCodec : IEventDeserializer<DocumentWorkItem>
{
    public DecodedEvent<DocumentWorkItem> Deserialize(string json, EventPosition position)
    {
        if (position.Topic is DocumentEventTypes.LegacyUploaded or DocumentEventTypes.LegacyExtracted)
        {
            var message = JsonSerializer.Deserialize<DocumentWorkItem>(json, EventJson.Options) ?? throw new JsonException();
            if (message.SchemaVersion != "1.0" || message.EventType != position.Topic)
            {
                throw new JsonException();
            }
            return new(message, message.EventId, message.CorrelationId, VerificationId: message.VerificationId);
        }
        var envelope = EventEnvelopeJson.Deserialize<DocumentEventPayload>(json, position.Topic);
        if (envelope.VerificationId is null)
        {
            throw new JsonException();
        }
        var data = envelope.Payload;
        if (data.CaptureId == Guid.Empty || data.BlobId == Guid.Empty || data.AttemptNumber < 1)
        {
            throw new JsonException();
        }
        if (position.Topic == DocumentEventTypes.Uploaded &&
            (data.SourceEventId is not null || data.Extraction is not null || data.Delivery is not null || data.Outcome is not null || data.Reason is not null))
        {
            throw new JsonException();
        }
        if ((position.Topic is DocumentEventTypes.Extracted or DocumentEventTypes.PreviousExtracted) && (data.SourceEventId is null || data.SourceEventId == Guid.Empty || data.Extraction is null || data.Delivery is null))
        {
            throw new JsonException();
        }
        return new(new DocumentWorkItem(data.SourceEventId ?? envelope.EventId, envelope.TenantId, envelope.VerificationId.Value,
            envelope.CorrelationId, envelope.SchemaVersion, envelope.EventType, envelope.OccurredAt,
            data.CaptureId, data.AttemptNumber, data.BlobId, envelope.EventId), envelope.EventId, envelope.CorrelationId, envelope.TraceParent, envelope.VerificationId);
    }
}
