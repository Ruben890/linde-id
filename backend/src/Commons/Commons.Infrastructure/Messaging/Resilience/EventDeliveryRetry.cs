using System.Text.Json;
using Polly;
using Polly.Retry;

namespace Commons.Infrastructure.Messaging.Resilience;

public sealed class EventDeliveryRetry
{
    private static readonly ResiliencePropertyKey<int> Attempt = new("event-delivery-attempt");
    private readonly ResiliencePipeline pipeline;

    public EventDeliveryRetry(TimeSpan? delay = null)
    {
        pipeline = new ResiliencePipelineBuilder()
            .AddRetry(new RetryStrategyOptions
            {
                ShouldHandle = args => ValueTask.FromResult(args.Outcome.Exception is not null &&
                    !args.Context.CancellationToken.IsCancellationRequested),
                MaxRetryAttempts = int.MaxValue,
                Delay = delay ?? TimeSpan.FromSeconds(2),
                MaxDelay = TimeSpan.FromSeconds(16),
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true,
                OnRetry = args =>
                {
                    args.Context.Properties.Set(Attempt, args.AttemptNumber + 1);
                    return ValueTask.CompletedTask;
                }
            })
            .Build();
    }

    public async Task ExecuteAsync(Func<CancellationToken, Task> process,
        Func<CancellationToken, Task> reject, CancellationToken cancellationToken)
    {
        var context = ResilienceContextPool.Shared.Get(cancellationToken);
        context.Properties.Set(Attempt, 0);
        try
        {
            await pipeline.ExecuteAsync(async current =>
            {
                try
                {
                    await process(current.CancellationToken);
                }
                catch (Exception error) when (!current.CancellationToken.IsCancellationRequested)
                {
                    current.Properties.TryGetValue(Attempt, out var attempt);
                    if (error is not (JsonException or ArgumentException) && attempt < 7)
                    {
                        throw;
                    }

                    // A failed durable rejection must never acknowledge the record. The next delivery
                    // reprocesses it, preserving inbox deduplication and the existing recovery behavior.
                    await reject(current.CancellationToken);
                }
            }, context);
        }
        finally
        {
            ResilienceContextPool.Shared.Return(context);
        }
    }
}
