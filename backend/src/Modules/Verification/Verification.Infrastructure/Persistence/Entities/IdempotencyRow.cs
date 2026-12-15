using Verification.Application.Enums;

namespace Verification.Infrastructure.Persistence.Entities;

public sealed class IdempotencyRow
{
    public Guid CorrelationId { get; set; }
    public Guid TenantId { get; set; }
    public SessionOperation Operation { get; set; }
    public string KeyHash { get; set; } = string.Empty;
    public string RequestHash { get; set; } = string.Empty;
    public string ResponseJson { get; set; } = string.Empty;
}
