namespace ConnectorGateway.Domain.Entities;
public sealed class ConnectorCredential
{
    public Guid Id { get; set; }
    public Guid ConnectorId { get; set; }
    public Guid TenantId { get; set; }
    public string Hash { get; set; } = string.Empty;
    public string ProtectedSecret { get; set; } = string.Empty;
    public int Environment { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}
