using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Documents.Infrastructure.Persistence.Entities;

namespace Documents.Infrastructure.Persistence.Configurations;

public sealed class SessionAccessConfiguration : IEntityTypeConfiguration<SessionAccess>
{
    public void Configure(EntityTypeBuilder<SessionAccess> builder)
    {
        builder.ToTable("sessions", "verification", table => table.ExcludeFromMigrations());
        builder.HasKey(row => new { row.TenantId, row.Id });
        builder.Property(row => row.DocumentProfile).HasConversion<string>();
    }
}
