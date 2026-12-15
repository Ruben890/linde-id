using Verification.Application.Enums;

namespace Verification.Infrastructure.Persistence.Entities;

public sealed class SessionAuditRow
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid VerificationId { get; set; }
    public Guid CorrelationId { get; set; }
    public SessionAuditAction Action { get; set; }
    public long Version { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
}
