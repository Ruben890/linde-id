using Administration.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Administration.Infrastructure.Persistence.Configurations;
internal sealed class CredentialSecretConfiguration : IEntityTypeConfiguration<CredentialSecret>
{
    public void Configure(EntityTypeBuilder<CredentialSecret> entity)
    {
        entity.HasOne<Company.Domain.Entities.ApiCredential>().WithMany().HasForeignKey(row => row.CredentialId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<Company.Domain.Entities.CompanyAccount>().WithMany().HasForeignKey(row => row.TenantId).OnDelete(DeleteBehavior.Restrict);
        entity.ToTable("credential_secrets", "administration");
        entity.HasKey(row => row.CredentialId);
    }
}
