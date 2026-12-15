using System.Diagnostics;
using System.Text.Json;
using Commons.Application.DTOs.Messaging;
using Commons.Application.Interfaces.Messaging;
using Commons.Contracts.Events;
using Commons.Infrastructure.Messaging.Serialization;
using Verification.Application.Constants.Events;
using Verification.Application.DTOs.Events;

namespace Verification.Infrastructure.Messaging.Serialization;

public sealed class CaptureEventCodec : IEventDeserializer<CaptureEvent>
{
    public static string Serialize(CaptureEvent message, Guid? causationId = null) => EventEnvelopeJson.Serialize(new EventEnvelope<CaptureEventPayload>(
        message.EventId, message.EventType, EventEnvelopeJson.Version, message.TenantId, message.VerificationId,
        message.CorrelationId, causationId, message.OccurredAt, "verification",
        new(message.CaptureId, message.AttemptNumber, message.BlobId, message.Reason), Activity.Current?.Id));

    public DecodedEvent<CaptureEvent> Deserialize(string json, EventPosition position)
    {
        if (position.Topic is EventNames.LegacyUploaded or EventNames.LegacyQuality)
        {
            var legacy = JsonSerializer.Deserialize<CaptureEvent>(json, EventJson.Options) ?? throw new JsonException();
            if (!EventNames.IsSupported(legacy.EventType, legacy.SchemaVersion) || legacy.EventType != position.Topic)
            {
                throw new JsonException();
            }
            return new(legacy, legacy.EventId, legacy.CorrelationId, VerificationId: legacy.VerificationId);
        }
        var envelope = EventEnvelopeJson.Deserialize<CaptureEventPayload>(json, position.Topic);
        var data = envelope.Payload;
        if (envelope.VerificationId is null)
        {
            throw new JsonException();
        }
        return new(new CaptureEvent(envelope.EventId, envelope.TenantId, envelope.VerificationId.Value,
            envelope.CorrelationId, envelope.SchemaVersion, envelope.EventType, envelope.OccurredAt,
            data.CaptureId, data.AttemptNumber, data.BlobId, data.Reason), envelope.EventId, envelope.CorrelationId, envelope.TraceParent, envelope.VerificationId);
    }
}
