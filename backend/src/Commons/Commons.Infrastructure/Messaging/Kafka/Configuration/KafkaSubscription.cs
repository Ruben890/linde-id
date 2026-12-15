using System.Text.Json;

namespace Commons.Infrastructure.Messaging.Kafka.Configuration;

public sealed record KafkaSubscription(string GroupId, IReadOnlyList<string> Topics, JsonSerializerOptions SerializerOptions,
    int MaximumMessageCharacters = 4096);
