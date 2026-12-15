using Commons.Contracts.Connector.V1;
using ConnectorGateway.Application.DTOs;

namespace ConnectorGateway.Application.Interfaces;

public interface IConnectorStore
{
    Task<ConnectorIdentity?> AuthenticateAsync(string credential, CancellationToken ct);
    Task<bool> IsDocumentObserverAsync(ConnectorIdentity identity, CancellationToken ct);
    Task<bool> RegisterAsync(ConnectorIdentity identity, ConnectorHello hello, CancellationToken ct);
    Task<ValidationJob?> LeaseAsync(ConnectorIdentity identity, CancellationToken ct);
    Task<bool> AcknowledgeAsync(ConnectorIdentity identity, JobAcknowledgement acknowledgement, CancellationToken ct);
    Task<bool> CompleteAsync(ConnectorIdentity identity, ValidationResult result, CancellationToken ct);
    Task EnqueueAsync(Guid connectorId, ValidationJob job, CancellationToken ct);
    Task<bool> IsLeaseActiveAsync(ConnectorIdentity identity, Guid job, Guid lease, CancellationToken ct);
    Task CancelAsync(Guid tenantId, Guid jobId, CancellationToken ct);
}
