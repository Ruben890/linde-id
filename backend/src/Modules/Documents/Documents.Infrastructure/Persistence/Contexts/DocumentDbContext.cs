using Commons.Infrastructure.Messaging.Persistence.Configurations;
using Documents.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace Documents.Infrastructure.Persistence.Contexts;

public sealed class DocumentDbContext(DbContextOptions<DocumentDbContext> options) : DbContext(options)
{
    public DbSet<SessionAccess> Sessions => Set<SessionAccess>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("documents");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DocumentDbContext).Assembly);
        modelBuilder.ApplyConfiguration(new OutboxRowConfiguration());
        modelBuilder.ApplyConfiguration(new DeadLetterRowConfiguration());
    }
}
