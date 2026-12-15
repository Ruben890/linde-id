using Documents.Application.DTOs.Documents;

namespace Documents.Application.Interfaces;

public interface IDocumentTextReader
{
    Task<DocumentTextReadResult> ReadAsync(ReadOnlyMemory<byte> image, DocumentInput input, CancellationToken cancellationToken);
}
