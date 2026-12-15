using Commons.Application.DTOs.Messaging;
using Commons.Application.Interfaces.Messaging;
using Commons.Contracts.Events;

namespace Commons.Infrastructure.Messaging.Serialization;

public sealed class StandardEventDeserializer<TPayload> : IEventDeserializer<EventEnvelope<TPayload>>
{
    public DecodedEvent<EventEnvelope<TPayload>> Deserialize(string json, EventPosition position)
    {
        var message = EventEnvelopeJson.Deserialize<TPayload>(json, position.Topic);
        return new(message, message.EventId, message.CorrelationId, message.TraceParent);
    }
}
