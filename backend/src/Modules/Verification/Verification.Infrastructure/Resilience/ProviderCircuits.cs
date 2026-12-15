using Commons.Infrastructure.Resilience;

namespace Verification.Infrastructure.Resilience;

public sealed class ProviderCircuits(TimeProvider clock)
{
    public DependencyCircuit Storage { get; } = new(clock, exception =>
        exception is HttpRequestException or TimeoutException ||
        exception is IOException and not FileNotFoundException);

}
