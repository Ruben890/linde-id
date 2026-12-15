using Commons.Contracts.Connector.V1;

namespace ConnectorGateway.Application.Interfaces;

public interface IDocumentObservationQueries
{
    Task<Guid?> FindObserverTargetAsync(Guid tenantId, CancellationToken ct);

    Task<bool> IsObservationCurrentAsync(DocumentScanned document, CancellationToken ct);
}
