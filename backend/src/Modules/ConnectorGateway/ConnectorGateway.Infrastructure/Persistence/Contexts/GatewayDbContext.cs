using ConnectorGateway.Domain.Entities;
using ConnectorGateway.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Company.Domain.Entities;
using Company.Infrastructure.Persistence.Contexts;

namespace ConnectorGateway.Infrastructure.Persistence.Contexts;

public sealed class GatewayDbContext(DbContextOptions<GatewayDbContext> options) : DbContext(options)
{
    public DbSet<DocumentTag> DocumentTags => Set<DocumentTag>();
    public DbSet<ConnectorAudit> Audits => Set<ConnectorAudit>();
    public DbSet<ValidationJobRecord> Jobs => Set<ValidationJobRecord>();
    public DbSet<ConnectorCredential> Credentials => Set<ConnectorCredential>();
    public DbSet<ConnectorRegistration> Registrations => Set<ConnectorRegistration>();
    public DbSet<CompanyAccount> Accounts => Set<CompanyAccount>();
    public DbSet<SessionAccess> Sessions => Set<SessionAccess>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema("tenancy");
        model.ApplyConfigurationsFromAssembly(typeof(CompanyDbContext).Assembly);
        model.ApplyConfigurationsFromAssembly(typeof(GatewayDbContext).Assembly);
    }
}
