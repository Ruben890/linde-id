using System.Security.Cryptography;
using Commons.Application.Storage;
using Documents.Application.DTOs.Documents;
using Documents.Application.Interfaces;
using Documents.Infrastructure.Configuration.Options;

namespace Documents.Infrastructure.Storage;

public sealed class SnapshotImageReader(DocumentStorageOptions captures,
    DocumentProcessingOptions options, ICaptureObjectStorage objects) : IDocumentImageReader
{
    public async Task<byte[]> ReadAsync(DocumentInput input, CancellationToken cancellationToken)
    {
        if (input.Length is < 1 || input.Length > options.MaximumImageBytes)
        {
            throw new InvalidDataException("Document image exceeds the processing limit.");
        }
        await using var stream = await OpenAsync(input, cancellationToken);
        var buffer = new byte[checked((int)input.Length)];
        try
        {
            await stream.ReadExactlyAsync(buffer, cancellationToken);
            if (await stream.ReadAsync(new byte[1], cancellationToken) != 0 ||
                !CryptographicOperations.FixedTimeEquals(SHA256.HashData(buffer), Convert.FromHexString(input.Sha256)))
            {
                throw new InvalidDataException("Document snapshot integrity mismatch.");
            }
            return buffer;
        }
        catch
        {
            CryptographicOperations.ZeroMemory(buffer);
            throw;
        }
    }

    private async Task<Stream> OpenAsync(DocumentInput input, CancellationToken cancellationToken)
    {
        if (input.Snapshot != objects.SnapshotVersion)
        {
            throw new FileNotFoundException("Capture snapshot provider is unavailable.");
        }

        return (await objects.OpenAsync(captures.Container, objects.SnapshotKey(input.Event.BlobId),
            cancellationToken)).Content;
    }
}
