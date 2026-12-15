namespace Company.Infrastructure.Persistence.Entities;

public sealed class CompanyProfile
{
    public Guid TenantId { get; set; }
    public string ProtectedName { get; set; } = string.Empty;
    public string? ProtectedAddress { get; set; }
    public string? ProtectedWebsite { get; set; }
    public string? ProtectedRnc { get; set; }
    public string NameHash { get; set; } = string.Empty;
}
