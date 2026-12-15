using Commons.Application.DTOs.Results;
using Commons.Contracts.Connector.V1;
using ConnectorGateway.Application.DTOs;
using ConnectorGateway.Application.Enums;

namespace ConnectorGateway.Application.Interfaces;

public interface IDocumentDispatchQueue
{
    Result<ObservationReceipt> Enqueue(DocumentScanned document);
    ObservationReceipt? Find(Guid tenantId, Guid eventId);
    IAsyncEnumerable<DocumentScanned> ReadAllAsync(CancellationToken cancellationToken);
    void Complete(Guid tenantId, Guid eventId, ObservationDispatchStatus status, DocumentVerificationStatus verification = DocumentVerificationStatus.NotEvaluated);
}
