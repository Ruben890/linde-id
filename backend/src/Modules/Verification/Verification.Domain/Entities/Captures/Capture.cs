using Verification.Domain.Enums.Captures;
namespace Verification.Domain.Entities.Captures;

public sealed class Capture
{
    private Capture() { }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid VerificationId { get; private set; }
    public Guid BlobId { get; private set; }
    public Guid CorrelationId { get; private set; }
    public CaptureSide Side { get; private set; }
    public CaptureStatus Status { get; private set; }
    public int AttemptNumber { get; private set; }
    public int Revision { get; private set; }
    public long Length { get; private set; }
    public string Sha256 { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public string KeyHash { get; private set; } = string.Empty;
    public string RequestHash { get; private set; } = string.Empty;
    public DateTimeOffset AuthorizedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public string? Snapshot { get; private set; }

    public static Capture Authorize(Guid tenantId, Guid verificationId, Guid correlationId, CaptureSide side,
        int attempt, int revision, long length, string sha256, string contentType, string keyHash,
        string requestHash, DateTimeOffset now, DateTimeOffset expiresAt)
    {
        if (tenantId == Guid.Empty || verificationId == Guid.Empty || correlationId == Guid.Empty ||
            !Enum.IsDefined(side) || attempt < 1 || revision < 1 || length < 1 || expiresAt <= now ||
            sha256.Length != 64 || !sha256.All(char.IsAsciiHexDigit))
        {
            throw new ArgumentException("Invalid capture allocation.");
        }
        return new Capture
        {
            Id = Guid.NewGuid(),
            BlobId = Guid.NewGuid(),
            TenantId = tenantId,
            VerificationId = verificationId,
            CorrelationId = correlationId,
            Side = side,
            AttemptNumber = attempt,
            Revision = revision,
            Length = length,
            Sha256 = sha256.ToLowerInvariant(),
            ContentType = contentType,
            KeyHash = keyHash,
            RequestHash = requestHash,
            AuthorizedAt = now,
            ExpiresAt = expiresAt,
            Status = CaptureStatus.AUTHORIZED
        };
    }

    public void Uploaded(string snapshot)
    {
        if (Status != CaptureStatus.AUTHORIZED || string.IsNullOrWhiteSpace(snapshot))
        {
            throw new InvalidOperationException("Capture cannot be uploaded.");
        }
        Snapshot = snapshot;
        Status = CaptureStatus.UPLOADED;
    }

    public void StartProcessing()
    {
        if (Status == CaptureStatus.UPLOADED)
        {
            Status = CaptureStatus.PROCESSING;
        }
    }

    public void ApplyQuality(QualityReason reason)
    {
        if (Status is not (CaptureStatus.UPLOADED or CaptureStatus.PROCESSING) || !Enum.IsDefined(reason))
        {
            throw new InvalidOperationException("Capture cannot accept quality.");
        }
        Status = reason == QualityReason.NONE ? CaptureStatus.ACCEPTED : CaptureStatus.RECAPTURE_REQUIRED;
    }

    public void Supersede() => Status = CaptureStatus.SUPERSEDED;
}
