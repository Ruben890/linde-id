using ConnectorGateway.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConnectorGateway.Infrastructure.Persistence.Configurations;
internal sealed class ConnectorRegistrationConfiguration : IEntityTypeConfiguration<ConnectorRegistration>
{
    public void Configure(EntityTypeBuilder<ConnectorRegistration> entity)
    {
        entity.ToTable("registrations", "gateway");
        entity.HasKey(row => row.Id);
    }
}
