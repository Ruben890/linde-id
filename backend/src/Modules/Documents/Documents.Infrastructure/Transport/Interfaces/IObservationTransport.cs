using Documents.Infrastructure.Transport.DTOs;
using Commons.Application.DTOs.Results;
using Commons.Contracts.Connector.V1;

namespace Documents.Infrastructure.Transport.Interfaces;

// Transport boundary for the existing, versioned observation contract.
public interface IObservationTransport
{
    Task<Result<DocumentObservationReceipt>?> SubmitAsync(DocumentScanned document, CancellationToken cancellationToken);

    Task<Result<DocumentObservationReceipt>?> FindAsync(Guid companyId, Guid eventId, CancellationToken cancellationToken);
}
