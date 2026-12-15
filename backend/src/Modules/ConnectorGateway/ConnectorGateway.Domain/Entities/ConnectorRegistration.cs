namespace ConnectorGateway.Domain.Entities;
public sealed class ConnectorRegistration
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string CapabilitiesJson { get; set; } = string.Empty;
    public DateTimeOffset LastSeenAt { get; set; }
}
