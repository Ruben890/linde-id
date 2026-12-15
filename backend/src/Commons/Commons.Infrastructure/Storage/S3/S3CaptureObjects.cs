using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Commons.Application.Storage;

namespace Commons.Infrastructure.Storage.S3;

public sealed class S3CaptureObjects(IAmazonS3 client, bool localEmulator = false) : ICaptureObjectStorage
{
    public const string Snapshot = "s3-v1";

    public string SnapshotVersion => Snapshot;

    string ICaptureObjectStorage.SnapshotKey(Guid blobId) => SnapshotKey(blobId);

    public static string SnapshotKey(Guid blobId) => $"snapshots/{blobId:N}";

    public Uri Authorize(string bucket, Guid blobId, string contentType, DateTimeOffset expires) =>
        new(client.GetPreSignedURL(new GetPreSignedUrlRequest
        {
            BucketName = bucket,
            Key = blobId.ToString("N"),
            ContentType = contentType,
            Protocol = Uri.TryCreate(client.Config.ServiceURL, UriKind.Absolute, out var endpoint) &&
                endpoint.Scheme == Uri.UriSchemeHttp ? Protocol.HTTP : Protocol.HTTPS,
            Verb = HttpVerb.PUT,
            Expires = expires.UtcDateTime
        }));

    public async Task<CaptureObjectRead> OpenAsync(string bucket, string key, CancellationToken token)
    {
        try
        {
            var result = await client.GetObjectAsync(bucket, key, token);
            return new(result.ResponseStream, result.ContentLength, result.Headers.ContentType, result.LastModified);
        }
        catch (AmazonS3Exception error)
        {
            throw StorageError(error);
        }
    }

    public async Task<CaptureObjectMetadata?> HeadAsync(string bucket, string key, CancellationToken token)
    {
        try
        {
            var result = await client.GetObjectMetadataAsync(bucket, key, token);
            return new(result.ContentLength, result.ETag, result.Metadata["x-amz-meta-expires-at"]);
        }
        catch (AmazonS3Exception error) when (error.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
        catch (AmazonS3Exception error)
        {
            throw StorageError(error);
        }
    }

    public async Task<bool> PutOnceAsync(string bucket, string key, Stream content, string contentType,
        string side, CancellationToken token, string? expires = null)
    {
        var request = new PutObjectRequest
        {
            BucketName = bucket,
            Key = key,
            InputStream = content,
            ContentType = contentType,
            IfNoneMatch = "*",
            AutoCloseStream = false,
            UseChunkEncoding = false,
            TagSet = [new Tag { Key = "capture-side", Value = side }]
        };
        if (expires is not null)
        {
            request.Metadata["expires-at"] = expires;
            request.Headers.CacheControl = "no-store, private";
        }
        try
        {
            await client.PutObjectAsync(request, token);
            return true;
        }
        catch (AmazonS3Exception error) when (error.StatusCode == HttpStatusCode.PreconditionFailed)
        {
            return false;
        }
        catch (AmazonS3Exception error)
        {
            throw StorageError(error);
        }
    }

    public async Task<(IReadOnlyList<string> Keys, string? Next)> ListAsync(string bucket, string prefix,
        string? next, CancellationToken token)
    {
        try
        {
            var result = await client.ListObjectsV2Async(new ListObjectsV2Request
            {
                BucketName = bucket,
                Prefix = prefix,
                ContinuationToken = next,
                MaxKeys = 100
            }, token);
            return (result.S3Objects?.Select(item => item.Key).ToArray() ?? [], result.NextContinuationToken);
        }
        catch (AmazonS3Exception error)
        {
            throw StorageError(error);
        }
    }

    public async Task DeleteAsync(string bucket, string key, string etag, CancellationToken token)
    {
        try
        {
            await client.DeleteObjectAsync(new DeleteObjectRequest { BucketName = bucket, Key = key, IfMatch = etag }, token);
        }
        catch (AmazonS3Exception error) when (error.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.PreconditionFailed)
        {
            // A concurrent cleanup or changed ETag is safe to skip.
        }
        catch (AmazonS3Exception error) when (localEmulator && error.StatusCode == HttpStatusCode.NotImplemented)
        {
            // The local emulator lacks If-Match on DeleteObject. Diagnostic copies are write-once.
            if (await HeadAsync(bucket, key, token) is { ETag: var current } && current == etag)
            {
                try
                {
                    await client.DeleteObjectAsync(bucket, key, token);
                }
                catch (AmazonS3Exception deleteError)
                {
                    throw StorageError(deleteError);
                }
            }
        }
        catch (AmazonS3Exception error)
        {
            throw StorageError(error);
        }
    }

    public async Task<bool> PurgeAsync(string bucket, string key, CancellationToken token)
    {
        try
        {
            var page = await client.ListVersionsAsync(new ListVersionsRequest
            {
                BucketName = bucket,
                Prefix = key,
                MaxKeys = 100
            }, token);
            foreach (var version in page.Versions ?? [])
            {
                if (version.Key == key)
                {
                    await client.DeleteObjectAsync(new DeleteObjectRequest
                    {
                        BucketName = bucket,
                        Key = key,
                        VersionId = version.VersionId
                    }, token);
                }
            }
            return page.IsTruncated != true;
        }
        catch (AmazonS3Exception error)
        {
            throw StorageError(error);
        }
    }

    public async Task TagSnapshotAsync(string bucket, Guid blobId, string side, string documentTag,
        CancellationToken token)
    {
        try
        {
            await client.PutObjectTaggingAsync(new PutObjectTaggingRequest
            {
                BucketName = bucket,
                Key = SnapshotKey(blobId),
                Tagging = new Tagging
                {
                    TagSet =
                    [
                        new Tag { Key = "capture-side", Value = side },
                        new Tag { Key = "document-tag", Value = documentTag }
                    ]
                }
            }, token);
        }
        catch (AmazonS3Exception error)
        {
            throw StorageError(error);
        }
    }

    private static IOException StorageError(AmazonS3Exception error) =>
        error.StatusCode == HttpStatusCode.NotFound
            ? new FileNotFoundException("Capture object is unavailable.")
            : new IOException("S3 capture storage request failed.");
}
