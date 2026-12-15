using ConnectorGateway.Application.Configuration;
using System.Collections.Concurrent;
using System.Threading.Channels;
using Commons.Contracts.Connector.V1;
using Polly;
using Polly.CircuitBreaker;

namespace ConnectorGateway.Infrastructure.Delivery.Models;

internal sealed class ObservationSubscription(DocumentDispatchOptions options)
{
    public Channel<DocumentScanned> Events { get; } = Channel.CreateBounded<DocumentScanned>(options.SubscriptionQueueCapacity);
    public ConcurrentDictionary<Guid, PendingObservation> Pending { get; } = new();
    public ResiliencePipeline Circuit { get; } = new ResiliencePipelineBuilder().AddCircuitBreaker(new CircuitBreakerStrategyOptions
    {
        FailureRatio = options.CircuitFailureRatio,
        MinimumThroughput = options.CircuitMinimumThroughput,
        SamplingDuration = TimeSpan.FromSeconds(options.CircuitSamplingSeconds),
        BreakDuration = TimeSpan.FromSeconds(options.CircuitBreakSeconds),
        ShouldHandle = new PredicateBuilder().Handle<IOException>()
    }).Build();
}
