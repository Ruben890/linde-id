using Commons.Application.DTOs.Results;
using Commons.Contracts.Connector.V1;
using ConnectorGateway.Application.DTOs;

namespace ConnectorGateway.Application.Interfaces;

public interface IObservationIngress
{
    bool IsAuthorized(string key);
    Result<ObservationReceipt> Unauthorized();
    Result<ObservationReceipt> InvalidRequest();
    Task<Result<ObservationReceipt>> SubmitAsync(DocumentScanned document, CancellationToken cancellationToken);
    Result<ObservationReceipt> Find(Guid tenantId, Guid eventId);
}
