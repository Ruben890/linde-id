using System.Text.Json;
using Commons.Infrastructure.Messaging.Serialization;
using System.Text;
using Commons.Application.Interfaces.Messaging;
using Commons.Infrastructure.Messaging.Kafka.Configuration;
using Commons.Infrastructure.Messaging.Kafka.Exceptions;
using Commons.Infrastructure.Resilience;
using Confluent.Kafka;

namespace Commons.Infrastructure.Messaging.Kafka.Services;

public sealed class KafkaEventPublisher : IEventPublisher, IDisposable
{
    private readonly IProducer<string, string> producer;
    private readonly DependencyCircuit circuit;

    public KafkaEventPublisher(KafkaOptions options, TimeProvider clock)
    {
        circuit = new DependencyCircuit(clock, error => error is KafkaException or IOException or TimeoutException);
        producer = new ProducerBuilder<string, string>(new ProducerConfig
        {
            BootstrapServers = options.BootstrapServers,
            EnableIdempotence = true,
            Acks = Acks.All,
            MessageTimeoutMs = 10000,
            RequestTimeoutMs = 5000,
            SocketTimeoutMs = 10000,
            QueueBufferingMaxMessages = 100,
            QueueBufferingMaxKbytes = 1024,
            MessageMaxBytes = 1048576
        }).SetLogHandler((_, _) => { }).SetErrorHandler((_, _) => { }).Build();
    }

    public async Task PublishJsonAsync(string topic, string key, string json, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(topic) || topic.Length > 249 || string.IsNullOrEmpty(key) || key.Length > 256 ||
            string.IsNullOrEmpty(json) || Encoding.UTF8.GetByteCount(json) > 1048000)
        {
            throw new ArgumentException("Invalid event envelope or size.");
        }
        if (topic.EndsWith(".v2", StringComparison.Ordinal) || topic.EndsWith(".v3", StringComparison.Ordinal))
        {
            _ = EventEnvelopeJson.Deserialize<JsonElement>(json, topic);
        }
        else if (topic.EndsWith(".v1", StringComparison.Ordinal))
        {
            using var legacy = JsonDocument.Parse(json);
            if (legacy.RootElement.GetProperty("eventType").GetString() != topic ||
                legacy.RootElement.GetProperty("schemaVersion").GetString() != "1.0")
            {
                throw new JsonException("Invalid legacy event metadata.");
            }
        }
        else
        {
            throw new ArgumentException("An explicitly versioned event type is required.");
        }
        try
        {
            await circuit.ExecuteAsync(async token =>
            {
                var result = await producer.ProduceAsync(topic, new Message<string, string> { Key = key, Value = json }, token);
                if (result.Status != PersistenceStatus.Persisted)
                {
                    throw new EventPublishException();
                }
                return true;
            }, cancellationToken);
        }
        catch (KafkaException)
        {
            throw new EventPublishException();
        }
    }

    public void Dispose() => producer.Dispose();
}
