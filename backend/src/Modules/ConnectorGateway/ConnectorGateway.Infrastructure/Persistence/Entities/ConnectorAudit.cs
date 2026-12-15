namespace ConnectorGateway.Infrastructure.Persistence.Entities;
public sealed class ConnectorAudit
{
    public Guid Id { get; set; }
    public Guid ActorId { get; set; }
    public Guid TenantId { get; set; }
    public Guid CredentialId { get; set; }
    public Guid CorrelationId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string RequestHash { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; }
}
