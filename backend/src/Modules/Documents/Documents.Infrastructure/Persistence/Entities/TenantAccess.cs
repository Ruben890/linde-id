namespace Documents.Infrastructure.Persistence.Entities;

public sealed class TenantAccess
{
    public Guid Id { get; set; }
    public bool IsEnabled { get; set; }
}
