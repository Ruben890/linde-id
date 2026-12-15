using ConnectorGateway.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConnectorGateway.Infrastructure.Persistence.Configurations;
internal sealed class ConnectorCredentialConfiguration : IEntityTypeConfiguration<ConnectorCredential>
{
    public void Configure(EntityTypeBuilder<ConnectorCredential> entity)
    {
        entity.ToTable("credentials", "gateway");
        entity.HasKey(row => row.Id);
        entity.HasOne<ConnectorRegistration>().WithMany().HasForeignKey(row => row.ConnectorId).OnDelete(DeleteBehavior.Restrict);
    }
}
