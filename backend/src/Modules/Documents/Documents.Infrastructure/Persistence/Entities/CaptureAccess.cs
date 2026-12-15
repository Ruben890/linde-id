using Documents.Infrastructure.Persistence.Enums;

namespace Documents.Infrastructure.Persistence.Entities;

public sealed class CaptureAccess
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid VerificationId { get; set; }
    public Guid BlobId { get; set; }
    public Guid CorrelationId { get; set; }
    public int AttemptNumber { get; set; }
    public int Revision { get; set; }
    public StoredCaptureSide Side { get; set; }
    public StoredCaptureStatus Status { get; set; }
    public string? Snapshot { get; set; }
    public long Length { get; set; }
    public string Sha256 { get; set; } = string.Empty;
}
