using System.Security.Cryptography;
using Commons.Application.Storage;
using Verification.Application.Exceptions.Storage;
using Verification.Application.Interfaces.Storage;
using Verification.Domain.Entities.Captures;
using Verification.Infrastructure.Configuration.Options;
using Verification.Infrastructure.Resilience;

namespace Verification.Infrastructure.Storage;

internal sealed class CaptureBlobStorage(ICaptureObjectStorage objects, CaptureProcessingOptions options,
    ProviderCircuits circuits) : IBlobStorage
{
    public Uri Authorize(Capture capture) =>
        objects.Authorize(options.Container, capture.BlobId, capture.ContentType, capture.ExpiresAt);

    public IReadOnlyDictionary<string, string> UploadHeaders(Capture capture) =>
        new Dictionary<string, string> { ["Content-Type"] = capture.ContentType };

    public Task<string> VerifyAndSnapshotAsync(Capture capture, CancellationToken cancellationToken) =>
        circuits.Storage.ExecuteAsync(token => new ValueTask<string>(VerifyAsync(capture, token)), cancellationToken).AsTask();

    private async Task<string> VerifyAsync(Capture capture, CancellationToken token)
    {
        try
        {
            var source = await objects.OpenAsync(options.Container, capture.BlobId.ToString("N"), token);
            await using var stream = source.Content;
            if (source.Length != capture.Length)
            {
                throw new IncompleteUploadException();
            }
            if (!string.Equals(source.ContentType, capture.ContentType, StringComparison.OrdinalIgnoreCase) ||
                source.LastModified is null || source.LastModified.Value.ToUniversalTime() > capture.ExpiresAt.AddSeconds(1))
            {
                throw new InvalidUploadException();
            }

            var bytes = new byte[checked((int)capture.Length)];
            try
            {
                await stream.ReadExactlyAsync(bytes, token);
                if (await stream.ReadAsync(new byte[1], token) != 0 ||
                    !CryptographicOperations.FixedTimeEquals(SHA256.HashData(bytes), Convert.FromHexString(capture.Sha256)))
                {
                    throw new InvalidUploadException();
                }

                using var verified = new MemoryStream(bytes, writable: false);
                await objects.PutOnceAsync(options.Container, objects.SnapshotKey(capture.BlobId),
                    verified, capture.ContentType, capture.Side.ToString().ToLowerInvariant(), token);
                return objects.SnapshotVersion;
            }
            finally
            {
                CryptographicOperations.ZeroMemory(bytes);
            }
        }
        catch (Exception error) when (error is FileNotFoundException or EndOfStreamException)
        {
            throw new IncompleteUploadException();
        }
    }
}
