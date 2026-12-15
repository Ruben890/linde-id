using ConnectorGateway.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConnectorGateway.Infrastructure.Persistence.Configurations;

internal sealed class CaptureAccessConfiguration : IEntityTypeConfiguration<CaptureAccess>
{
    public void Configure(EntityTypeBuilder<CaptureAccess> entity)
    {
        entity.ToTable("captures", "verification");
        entity.HasKey(row => new { row.TenantId, row.Id });
        entity.Property(row => row.Status).HasConversion<string>();
    }
}
