namespace ConnectorGateway.Infrastructure.Persistence.Entities;
public sealed class SessionAccess
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public int CurrentAttempt { get; set; }
}
