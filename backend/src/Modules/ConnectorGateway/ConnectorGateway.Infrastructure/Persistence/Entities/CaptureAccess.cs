using Verification.Domain.Enums.Captures;

namespace ConnectorGateway.Infrastructure.Persistence.Entities;

public sealed class CaptureAccess
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid VerificationId { get; set; }
    public int AttemptNumber { get; set; }
    public CaptureStatus Status { get; set; }
}
