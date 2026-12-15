using Documents.Application.DTOs.Documents;

namespace Documents.Application.Interfaces;

public interface IDocumentObservationPublisher
{
    Task<DocumentObservationResult> PublishAsync(DocumentInput input, ExtractedDocument document, CancellationToken cancellationToken);
}
