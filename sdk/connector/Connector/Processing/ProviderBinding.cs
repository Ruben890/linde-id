using System.Diagnostics;
using LindeId.Connector.Monitoring;
using LindeId.Connector.Abstractions;
using Commons.Contracts.Connector.V1;

namespace LindeId.Connector.Processing;
internal sealed class ProviderBinding<TResponse>(IProviderAdapter<TResponse> adapter, IResultMapper<TResponse> mapper, ConnectorCapability capability) : IProviderBinding
{
    public ConnectorCapability Capability { get; } = capability;

    public async Task<ValidationResult> QueryAsync(ValidationJob job, CancellationToken ct)
    {
        using var activity = ConnectorTelemetry.Activities.StartActivity("connector.query");
        var start = Stopwatch.GetTimestamp();
        try
        {
            var response = await adapter.QueryAsync(job.Identity.Clone(), ct);
            ConnectorTelemetry.Jobs.Add(1);
            return mapper.Map(response);
        }
        finally
        {
            ConnectorTelemetry.Duration.Record(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        }
    }
}
