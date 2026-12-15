namespace Administration.Infrastructure.Persistence.Entities;
public sealed class CredentialSecret
{
    public Guid CredentialId { get; set; }
    public Guid TenantId { get; set; }
    public string ProtectedValue { get; set; } = string.Empty;
}
