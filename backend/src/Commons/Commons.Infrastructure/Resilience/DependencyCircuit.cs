using Polly;
using Polly.CircuitBreaker;

namespace Commons.Infrastructure.Resilience;

public sealed class DependencyCircuit
{
    private readonly ResiliencePipeline pipeline;

    public DependencyCircuit(TimeProvider clock, Func<Exception, bool> shouldHandle)
    {
        pipeline = new ResiliencePipelineBuilder { TimeProvider = clock }
            .AddCircuitBreaker(new CircuitBreakerStrategyOptions
            {
                FailureRatio = 1,
                MinimumThroughput = 3,
                SamplingDuration = TimeSpan.FromSeconds(30),
                BreakDuration = TimeSpan.FromSeconds(30),
                ShouldHandle = arguments => ValueTask.FromResult(
                    arguments.Outcome.Exception is { } exception &&
                    exception is not OperationCanceledException && shouldHandle(exception))
            })
            .Build();
    }

    public ValueTask<T> ExecuteAsync<T>(Func<CancellationToken, ValueTask<T>> operation, CancellationToken cancellationToken) =>
        pipeline.ExecuteAsync(operation, cancellationToken);
}
