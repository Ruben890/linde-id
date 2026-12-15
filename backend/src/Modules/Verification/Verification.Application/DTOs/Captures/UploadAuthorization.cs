using Verification.Domain.Enums.Captures;
namespace Verification.Application.DTOs.Captures;

public sealed record UploadAuthorization(Guid CaptureId, Guid BlobId, CaptureSide Side, int AttemptNumber,
    int Revision, DateTimeOffset ExpiresAt, Uri UploadUrl, string Method, IReadOnlyDictionary<string, string> Headers)
{
    public override string ToString() => "UploadAuthorization [REDACTED]";
}
