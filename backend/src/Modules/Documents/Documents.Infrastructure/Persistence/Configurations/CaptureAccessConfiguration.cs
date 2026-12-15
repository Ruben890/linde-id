using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Documents.Infrastructure.Persistence.Entities;

namespace Documents.Infrastructure.Persistence.Configurations;

public sealed class CaptureAccessConfiguration : IEntityTypeConfiguration<CaptureAccess>
{
    public void Configure(EntityTypeBuilder<CaptureAccess> builder)
    {
        builder.ToTable("captures", "verification", table => table.ExcludeFromMigrations());
        builder.HasKey(row => new { row.TenantId, row.Id });
        builder.Property(row => row.Side).HasConversion<string>();
        builder.Property(row => row.Status).HasConversion<string>();
    }
}
