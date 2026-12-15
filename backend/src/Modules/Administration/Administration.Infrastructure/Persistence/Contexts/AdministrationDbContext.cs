using Administration.Infrastructure.Persistence.Entities;
using Auth.Domain.Entities;
using Auth.Infrastructure.Persistence.Configurations;
using Company.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Company.Domain.Entities;
using Company.Infrastructure.Persistence.Contexts;

namespace Administration.Infrastructure.Persistence.Contexts;

public sealed class AdministrationDbContext(DbContextOptions<AdministrationDbContext> options) : DbContext(options)
{
    public DbSet<Administrator> Administrators => Set<Administrator>();
    public DbSet<CompanyProfile> Companies => Set<CompanyProfile>();
    public DbSet<CredentialSecret> Secrets => Set<CredentialSecret>();
    public DbSet<CompanyAccount> Accounts => Set<CompanyAccount>();
    public DbSet<ApiCredential> Credentials => Set<ApiCredential>();
    public DbSet<AdminOperation> Operations => Set<AdminOperation>();

    public DbSet<WorkspaceRole> WorkspaceRoles => Set<WorkspaceRole>();
    public DbSet<WorkspaceGrant> WorkspaceGrants => Set<WorkspaceGrant>();
    public DbSet<WorkspaceVariable> WorkspaceVariables => Set<WorkspaceVariable>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<WorkspaceRole>().ToTable("workspace_roles", "administration").HasKey(row => row.Id);
        model.Entity<WorkspaceGrant>().ToTable("workspace_grants", "administration")
            .HasKey(row => new { row.UserId, row.EnvironmentId });
        model.Entity<WorkspaceVariable>().ToTable("workspace_variables", "administration")
            .HasKey(row => new { row.EnvironmentId, row.Name });
        model.ApplyConfiguration(new AdministratorConfiguration());
        model.HasDefaultSchema("tenancy");
        model.ApplyConfigurationsFromAssembly(typeof(CompanyDbContext).Assembly);
        model.ApplyConfigurationsFromAssembly(typeof(AdministrationDbContext).Assembly);
    }
}
