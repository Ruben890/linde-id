using Commons.Contracts.Connector.V1;
using LindeId.Connector.Documents.DTOs;
using LindeId.Connector.Documents.Interfaces;
using LindeId.Connector.Errors;
using Polly;
using Polly.CircuitBreaker;

namespace LindeId.Connector.Documents.Services;

internal sealed class DocumentIssuerBinding<TResponse>(IDocumentIssuerAdapter<TResponse> adapter, IDocumentIssuerMapper<TResponse> mapper) : IDocumentIssuerBinding
{
    private readonly ResiliencePipeline circuit = new ResiliencePipelineBuilder().AddCircuitBreaker(new CircuitBreakerStrategyOptions
    {
        FailureRatio = .5,
        MinimumThroughput = 4,
        SamplingDuration = TimeSpan.FromSeconds(30),
        BreakDuration = TimeSpan.FromSeconds(15),
        ShouldHandle = new PredicateBuilder().Handle<HttpRequestException>().Handle<IOException>().Handle<OperationCanceledException>()
    }).Build();

    public async Task<DocumentIssuerAttestation> QueryAsync(DocumentScannedEvent document, CancellationToken cancellationToken)
    {
        // No automatic retries: the issuer query may be non-idempotent.
        var response = await circuit.ExecuteAsync(token => new ValueTask<TResponse>(adapter.QueryAsync(document, token)), cancellationToken);
        try
        {
            var result = mapper.Map(response);
            if (result is null || result.CalculateSize() > 16384 || result.Status == ValidationStatus.Unspecified || !Enum.IsDefined(result.Status))
            {
                throw new ConnectorConfigurationException("Invalid document issuer mapper.");
            }
            return result;
        }
        catch (Exception)
        {
            throw new ConnectorConfigurationException("Invalid document issuer mapper.");
        }
    }
}
