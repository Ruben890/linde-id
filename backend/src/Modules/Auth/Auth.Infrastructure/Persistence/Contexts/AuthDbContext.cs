using Auth.Domain.Entities;
using Auth.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Company.Domain.Entities;
using Company.Infrastructure.Persistence.Contexts;

namespace Auth.Infrastructure.Persistence.Contexts;

public sealed class AuthDbContext(DbContextOptions<AuthDbContext> options) : DbContext(options)
{
    public DbSet<Administrator> Administrators => Set<Administrator>();
    public DbSet<CompanyAccount> Accounts => Set<CompanyAccount>();
    public DbSet<AuthenticationAudit> Operations => Set<AuthenticationAudit>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema("tenancy");
        model.ApplyConfigurationsFromAssembly(typeof(CompanyDbContext).Assembly);
        model.ApplyConfigurationsFromAssembly(typeof(AuthDbContext).Assembly);
    }
}
