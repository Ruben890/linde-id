using Verification.Domain.Enums;

namespace Verification.Infrastructure.Persistence.Entities;

internal sealed class CaptureCleanupSession
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public int CurrentAttempt { get; set; }
    public SessionStatus Status { get; set; }
}
