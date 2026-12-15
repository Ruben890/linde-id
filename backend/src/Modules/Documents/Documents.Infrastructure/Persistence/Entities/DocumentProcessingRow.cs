using Commons.Contracts.Documents.Enums;
using Documents.Domain.Enums;

namespace Documents.Infrastructure.Persistence.Entities;

public sealed class DocumentProcessingRow
{
    public Guid TenantId { get; set; }
    public Guid EventId { get; set; }
    public Guid VerificationId { get; set; }
    public Guid CaptureId { get; set; }
    public int AttemptNumber { get; set; }
    public string Fingerprint { get; set; } = string.Empty;
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public ExtractionStatus Extraction { get; set; }
    public DocumentDeliveryStatus Delivery { get; set; }
    public DocumentValidationOutcome? Comparison { get; set; }
    public DocumentValidationOutcome? Outcome { get; set; }
    public DocumentFailureReason? Reason { get; set; }
}
