namespace Commons.Application.Storage;

public interface ICaptureObjectStorage
{
    string SnapshotVersion { get; }

    string SnapshotKey(Guid blobId);

    Uri Authorize(string bucket, Guid blobId, string contentType, DateTimeOffset expires);

    Task<CaptureObjectRead> OpenAsync(string bucket, string key, CancellationToken token);

    Task<CaptureObjectMetadata?> HeadAsync(string bucket, string key, CancellationToken token);

    Task<bool> PutOnceAsync(string bucket, string key, Stream content, string contentType, string side,
        CancellationToken token, string? expires = null);

    Task<(IReadOnlyList<string> Keys, string? Next)> ListAsync(string bucket, string prefix, string? next,
        CancellationToken token);

    Task DeleteAsync(string bucket, string key, string etag, CancellationToken token);

    Task<bool> PurgeAsync(string bucket, string key, CancellationToken token);

    Task TagSnapshotAsync(string bucket, Guid blobId, string side, string documentTag, CancellationToken token);
}
