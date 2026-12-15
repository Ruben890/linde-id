using Commons.Contracts.Connector.V1;
using ConnectorGateway.Application.DTOs;

namespace ConnectorGateway.Application.Interfaces;

public interface IDocumentObservationDelivery
{
    Guid? FindTarget(Guid tenantId);
    bool Subscribe(ConnectorIdentity identity);
    DocumentScanned? Take(ConnectorIdentity identity);
    bool IsAwaitingAcknowledgement(ConnectorIdentity identity);
    DocumentVerificationStatus Acknowledge(ConnectorIdentity identity, DocumentObservationAcknowledgement acknowledgement);
    DocumentScanned? PendingDocument(ConnectorIdentity identity, string eventId);
    DocumentVerificationStatus FindOutcome(Guid tenantId, Guid connectorId, Guid eventId);
    Task<bool> DeliverAsync(Guid connectorId, DocumentScanned document, CancellationToken cancellationToken);
}
