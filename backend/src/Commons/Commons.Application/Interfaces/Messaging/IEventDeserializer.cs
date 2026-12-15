using Commons.Application.DTOs.Messaging;

namespace Commons.Application.Interfaces.Messaging;

public interface IEventDeserializer<TMessage>
{
    DecodedEvent<TMessage> Deserialize(string json, EventPosition position);
}
