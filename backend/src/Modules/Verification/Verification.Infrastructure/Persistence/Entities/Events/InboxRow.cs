namespace Verification.Infrastructure.Persistence.Entities.Events;

public sealed class InboxRow
{
    public Guid EventId { get; set; }
    public Guid TenantId { get; set; }
    public string Fingerprint { get; set; } = string.Empty;
}
