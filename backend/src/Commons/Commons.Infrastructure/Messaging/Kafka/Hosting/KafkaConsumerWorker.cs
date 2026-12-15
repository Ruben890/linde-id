using Commons.Infrastructure.Observability.Diagnostics;
using System.Diagnostics;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using Commons.Application.DTOs.Messaging;
using Commons.Application.Interfaces.Messaging;
using Commons.Infrastructure.Messaging.Kafka.Configuration;
using Commons.Infrastructure.Messaging.Resilience;
using Confluent.Kafka;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Polly;
using Polly.Retry;

namespace Commons.Infrastructure.Messaging.Kafka.Hosting;

public class KafkaConsumerWorker<TMessage, THandler> : BackgroundService
    where TMessage : class
    where THandler : class, IEventHandler<TMessage>
{
    private readonly IServiceScopeFactory scopes;
    private readonly KafkaOptions options;
    private readonly KafkaSubscription subscription;
    private readonly IEventDeserializer<TMessage> decoder;
    private static readonly ActivitySource Activities = new("LindeId.Messaging");

    public KafkaConsumerWorker(IServiceScopeFactory scopes, KafkaOptions options, KafkaSubscription subscription, IEventDeserializer<TMessage> decoder)
    {
        if (string.IsNullOrWhiteSpace(subscription.GroupId) || subscription.Topics.Count == 0 ||
            subscription.Topics.Any(string.IsNullOrWhiteSpace) || subscription.MaximumMessageCharacters is < 1 or > 1048576)
        {
            throw new ArgumentException("Invalid Kafka subscription.");
        }
        this.decoder = decoder;
        this.scopes = scopes;
        this.options = options;
        this.subscription = subscription with
        {
            Topics = subscription.Topics.ToArray()
        };
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var delivery = new EventDeliveryRetry();
        var polling = new ResiliencePipelineBuilder().AddRetry(new RetryStrategyOptions
        {
            ShouldHandle = new PredicateBuilder().Handle<ConsumeException>(),
            MaxRetryAttempts = int.MaxValue,
            Delay = TimeSpan.FromSeconds(1),
            MaxDelay = TimeSpan.FromSeconds(15),
            UseJitter = true
        }).Build();
        using var consumer = new ConsumerBuilder<string, string>(new ConsumerConfig
        {
            BootstrapServers = options.BootstrapServers,
            GroupId = subscription.GroupId,
            EnableAutoCommit = false,
            EnableAutoOffsetStore = false,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            MaxPartitionFetchBytes = 1048576,
            FetchMaxBytes = 1048576,
            MaxPollIntervalMs = 300000,
            SocketTimeoutMs = 10000,
            AllowAutoCreateTopics = false
        }).SetLogHandler((_, _) => { }).SetErrorHandler((_, _) => { }).Build();
        consumer.Subscribe(subscription.Topics);
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var record = await polling.ExecuteAsync(_ => ValueTask.FromResult(consumer.Consume(TimeSpan.FromMilliseconds(250))), stoppingToken);
                if (record is null)
                {
                    continue;
                }
                var position = new EventPosition(record.Topic, record.Partition.Value, record.Offset.Value, record.Message.Key ?? string.Empty);
                await delivery.ExecuteAsync(async token =>
                {
                    if (string.IsNullOrEmpty(record.Message.Value) || record.Message.Value.Length > subscription.MaximumMessageCharacters)
                    {
                        throw new JsonException();
                    }
                    var decoded = decoder.Deserialize(record.Message.Value, position);
                    using var activity = Activities.StartActivity("messaging.consume", ActivityKind.Consumer, decoded.TraceParent);
                    activity?.SetTag("messaging.destination.name", record.Topic);
                    activity?.SetTag("messaging.message.id", decoded.EventId);
                    activity?.SetTag("correlation.id", decoded.CorrelationId);
                    activity?.SetTag("verification.id", decoded.VerificationId?.ToString("D"));
                    using var scope = scopes.CreateScope();
                    var started = Stopwatch.GetTimestamp();
                    var success = false;
                    try
                    {
                        await scope.ServiceProvider.GetRequiredService<THandler>().HandleAsync(decoded.Message, position, token);
                        success = true;
                    }
                    finally
                    {
                        activity?.SetStatus(success ? ActivityStatusCode.Ok : ActivityStatusCode.Error);
                        scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(PlatformDiagnostics.SourceName).LogInformation("operation.completed {verification.id}", decoded.VerificationId?.ToString("D"));
                        PlatformDiagnostics.Record("messaging.consume", started, success);
                    }
                    scope.ServiceProvider.GetRequiredService<ILogger<KafkaConsumerWorker<TMessage, THandler>>>()
                        .LogInformation("EVENT_PROCESSED {EventId} {CorrelationId} {Topic} {Partition} {Offset}",
                            decoded.EventId, decoded.CorrelationId, position.Topic, position.Partition, position.Offset);
                    consumer.Commit(record);
                }, async token =>
                {
                    using var scope = scopes.CreateScope();
                    await scope.ServiceProvider.GetRequiredService<THandler>().RejectAsync(position, token);
                    consumer.Commit(record);
                }, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        finally { consumer.Close(); }
    }
}
