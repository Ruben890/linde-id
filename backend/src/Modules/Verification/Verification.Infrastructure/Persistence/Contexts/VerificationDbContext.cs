using Verification.Domain.Entities;
using Verification.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace Verification.Infrastructure.Persistence.Contexts;

public sealed class VerificationDbContext(DbContextOptions<VerificationDbContext> options) : DbContext(options)
{
    public DbSet<VerificationSession> Sessions => Set<VerificationSession>();
    public DbSet<IdempotencyRow> Operations => Set<IdempotencyRow>();
    public DbSet<SessionAuditRow> Audit => Set<SessionAuditRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new Commons.Infrastructure.Messaging.Persistence.Configurations.OutboxRowConfiguration());
        modelBuilder.ApplyConfiguration(new Commons.Infrastructure.Messaging.Persistence.Configurations.DeadLetterRowConfiguration());
        modelBuilder.HasDefaultSchema("verification");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(VerificationDbContext).Assembly);
    }
}
