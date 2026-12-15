using Documents.Application.DTOs.Documents;

namespace Documents.Application.Interfaces;

public interface IDocumentTagRecorder
{
    Task RecordAsync(DocumentInput capture, string tag, CancellationToken cancellationToken);
}
