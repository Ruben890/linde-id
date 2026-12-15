using ConnectorGateway.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConnectorGateway.Infrastructure.Persistence.Configurations;
internal sealed class ConnectorAuditConfiguration : IEntityTypeConfiguration<ConnectorAudit>
{
    public void Configure(EntityTypeBuilder<ConnectorAudit> entity)
    {
        entity.ToTable("audit", "gateway");
        entity.HasKey(row => new { row.ActorId, row.Id });
    }
}
