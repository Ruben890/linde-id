using Commons.Contracts.Documents.Enums;
using Documents.Application.DTOs.Documents;
using Documents.Application.DTOs.Events;
using Documents.Domain.Enums;

namespace Documents.Application.Interfaces;

public interface IDocumentProcessingRepository
{
    Task<DocumentInput?> TryStartAsync(DocumentWorkItem message, CancellationToken cancellationToken);

    Task<bool> IsCurrentAsync(DocumentWorkItem message, CancellationToken cancellationToken);

    Task<DocumentInput?> FindFrontAsync(DocumentWorkItem message, CancellationToken cancellationToken);

    Task CompleteAsync(DocumentWorkItem message, ExtractionStatus extraction, DocumentDeliveryStatus delivery,
        CancellationToken cancellationToken, DocumentValidationOutcome? comparison = null, DocumentFailureReason? reason = null);

    Task ValidateAsync(DocumentWorkItem message, CancellationToken cancellationToken);
}
