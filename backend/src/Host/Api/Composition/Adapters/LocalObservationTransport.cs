using Commons.Application.DTOs.Results;
using Commons.Contracts.Connector.V1;
using ConnectorGateway.Application.Interfaces;
using ConnectorGateway.Application.Enums;
using Documents.Infrastructure.Transport.Interfaces;
using Documents.Infrastructure.Transport.DTOs;
using Documents.Infrastructure.Transport.Enums;
using GatewayReceipt = ConnectorGateway.Application.DTOs.ObservationReceipt;

namespace LindeId.Api.Composition.Adapters;

// Composition joins module ports without a loopback HTTP request or an internal credential.
public sealed class LocalObservationTransport(IObservationIngress ingress) : IObservationTransport
{
    public async Task<Result<DocumentObservationReceipt>?> SubmitAsync(DocumentScanned document, CancellationToken cancellationToken) =>
        Map(await ingress.SubmitAsync(document, cancellationToken));

    public Task<Result<DocumentObservationReceipt>?> FindAsync(Guid companyId, Guid eventId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<Result<DocumentObservationReceipt>?>(Map(ingress.Find(companyId, eventId)));
    }

    private static Result<DocumentObservationReceipt> Map(Result<GatewayReceipt> result)
    {
        var receipt = result.Value;
        DocumentObservationReceipt? value = null;
        if (receipt is not null)
        {
            var status = receipt.Status switch
            {
                ObservationDispatchStatus.Pending => DocumentObservationReceiptStatus.Pending,
                ObservationDispatchStatus.Delivered => DocumentObservationReceiptStatus.Delivered,
                ObservationDispatchStatus.Cancelled => DocumentObservationReceiptStatus.Cancelled,
                _ => DocumentObservationReceiptStatus.NotDelivered
            };
            value = new(receipt.EventId, status, receipt.Verification);
        }
        return new(value, result.StatusCode, result.Code, result.Retryable);
    }
}
