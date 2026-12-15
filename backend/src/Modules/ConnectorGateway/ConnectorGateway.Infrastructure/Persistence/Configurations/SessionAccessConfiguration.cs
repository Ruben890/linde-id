using ConnectorGateway.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConnectorGateway.Infrastructure.Persistence.Configurations;
internal sealed class SessionAccessConfiguration : IEntityTypeConfiguration<SessionAccess>
{
    public void Configure(EntityTypeBuilder<SessionAccess> entity)
    {
        entity.ToTable("sessions", "verification");
        entity.HasKey(row => new { row.TenantId, row.Id });
    }
}
