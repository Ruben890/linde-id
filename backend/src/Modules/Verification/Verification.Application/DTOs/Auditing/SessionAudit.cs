using Verification.Application.Enums;
namespace Verification.Application.DTOs.Auditing;

public sealed record SessionAudit(Guid TenantId, Guid VerificationId, Guid CorrelationId,
    SessionAuditAction Action, long Version, DateTimeOffset OccurredAt);
