using System.Diagnostics;
using System.Text.Json;
using Commons.Contracts.Events;

namespace Commons.Infrastructure.Messaging.Serialization;

public static class EventEnvelopeJson
{
    public const string Version = "2.0";

    public static string Serialize<T>(EventEnvelope<T> message)
    {
        Validate(message, message.EventType);
        return JsonSerializer.Serialize(message, EventJson.Options);
    }

    public static EventEnvelope<T> Deserialize<T>(string json, string topic)
    {
        var message = JsonSerializer.Deserialize<EventEnvelope<T>>(json, EventJson.Options) ?? throw new JsonException();
        Validate(message, topic);
        return message;
    }

    private static void Validate<T>(EventEnvelope<T> message, string topic)
    {
        if (message.EventId == Guid.Empty || message.TenantId == Guid.Empty || message.CorrelationId == Guid.Empty ||
            message.VerificationId == Guid.Empty || message.CausationId == Guid.Empty || message.CausationId == message.EventId ||
            message.SchemaVersion != Version || string.IsNullOrEmpty(message.EventType) || message.EventType.Length > 64 ||
            !(message.EventType.EndsWith(".v2", StringComparison.Ordinal) || message.EventType.EndsWith(".v3", StringComparison.Ordinal)) || message.EventType != topic ||
            message.OccurredAt == default || message.OccurredAt.Offset != TimeSpan.Zero || message.Payload is null || message.Payload is JsonElement { ValueKind: JsonValueKind.Null or JsonValueKind.Undefined } ||
            string.IsNullOrWhiteSpace(message.Producer) || message.Producer.Length > 64 ||
            !message.Producer.All(value => char.IsAsciiLetterLower(value) || char.IsAsciiDigit(value) || value is '.' or '-') ||
            (message.TraceParent is not null && !ActivityContext.TryParse(message.TraceParent, null, out _)))
        {
            throw new JsonException("Invalid event metadata.");
        }
    }
}
