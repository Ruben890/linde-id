using ConnectorGateway.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConnectorGateway.Infrastructure.Persistence.Configurations;
internal sealed class ValidationJobRecordConfiguration : IEntityTypeConfiguration<ValidationJobRecord>
{
    public void Configure(EntityTypeBuilder<ValidationJobRecord> entity)
    {
        entity.ToTable("jobs", "gateway");
        entity.HasKey(row => row.Id);
        entity.Property(row => row.Version).IsConcurrencyToken();
        entity.HasIndex(row => new { row.TenantId, row.ConnectorId, row.State, row.Deadline });
    }
}
