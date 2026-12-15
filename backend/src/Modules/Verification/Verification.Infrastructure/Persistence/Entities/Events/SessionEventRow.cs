using Commons.Contracts.Documents.Enums;
using Verification.Domain.Enums.Captures;
namespace Verification.Infrastructure.Persistence.Entities.Events;

public sealed class SessionEventRow
{
    public long Sequence { get; set; }
    public Guid TenantId { get; set; }
    public Guid VerificationId { get; set; }
    public Guid CorrelationId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public long Version { get; set; }
    public Guid? CaptureId { get; set; }
    public CaptureSide? Side { get; set; }
    public CaptureAction Action { get; set; }
    public int AttemptNumber { get; set; }
    public DocumentFailureReason? Reason { get; set; }
}
