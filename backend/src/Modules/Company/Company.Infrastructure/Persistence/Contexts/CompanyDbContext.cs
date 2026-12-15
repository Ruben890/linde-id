using Company.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Company.Domain.Entities;

namespace Company.Infrastructure.Persistence.Contexts;

public sealed class CompanyDbContext(DbContextOptions<CompanyDbContext> options) : DbContext(options)
{
    public DbSet<CompanyProfile> Companies => Set<CompanyProfile>();
    public DbSet<CompanyAccount> Accounts => Set<CompanyAccount>();
    public DbSet<ApiCredential> Credentials => Set<ApiCredential>();
    public DbSet<CompanyAuditRow> Audit => Set<CompanyAuditRow>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema("tenancy");
        model.ApplyConfigurationsFromAssembly(typeof(CompanyDbContext).Assembly);
    }
}
