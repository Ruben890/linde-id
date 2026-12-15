using Verification.Domain.Entities.Captures;
using Verification.Domain.Enums.Captures;
using Verification.Infrastructure.Resilience;
using System.Security.Cryptography;
using Commons.Application.Storage;
using Verification.Infrastructure.Configuration.Options;

namespace Verification.Infrastructure.Storage.Quality;

internal sealed class SnapshotQualityAnalyzer(CaptureProcessingOptions options, ProviderCircuits circuits,
    ICaptureObjectStorage objects)
{
    private const int MaximumImageBytes = 10 * 1024 * 1024;

    public Task<QualityReason> AnalyzeAsync(Capture capture, bool passportPhoto, CancellationToken token)
    {
        if (capture.Length is < 1 or > MaximumImageBytes || capture.Snapshot is null)
        {
            return Task.FromResult(QualityReason.DOCUMENT_CROPPED);
        }

        return circuits.Storage.ExecuteAsync(
            cancellation => new ValueTask<QualityReason>(ReadAsync(capture, passportPhoto, cancellation)), token).AsTask();
    }

    private async Task<QualityReason> ReadAsync(Capture capture, bool passportPhoto, CancellationToken token)
    {
        var (content, length) = await OpenAsync(capture, token);
        await using var stream = content;
        var bytes = new byte[(int)capture.Length];
        try
        {
            // The immutable snapshot was fenced and hashed by ingestion before the upload event.
            if (length != bytes.Length)
            {
                return QualityReason.DOCUMENT_CROPPED;
            }

            await stream.ReadExactlyAsync(bytes, token);
            using var image = new MemoryStream(bytes, writable: false);
            return DocumentImageQuality.Evaluate(image, token, passportPhoto);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }

    private async Task<(Stream Content, long Length)> OpenAsync(Capture capture, CancellationToken token)
    {
        if (capture.Snapshot != objects.SnapshotVersion)
        {
            throw new FileNotFoundException("Capture snapshot provider is unavailable.");
        }

        var result = await objects.OpenAsync(options.Container, objects.SnapshotKey(capture.BlobId), token);
        return (result.Content, result.Length);
    }
}
