using Documents.Application.DTOs.Documents;

namespace Documents.Application.Interfaces;

public interface IDocumentImageReader
{
    Task<byte[]> ReadAsync(DocumentInput input, CancellationToken cancellationToken);
}
