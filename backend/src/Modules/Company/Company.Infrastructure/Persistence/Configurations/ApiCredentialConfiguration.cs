using Company.Domain.Entities;
using Microsoft.EntityFrameworkCore;

using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Company.Infrastructure.Persistence.Configurations;

internal sealed class ApiCredentialConfiguration : IEntityTypeConfiguration<ApiCredential>
{
    public void Configure(EntityTypeBuilder<ApiCredential> entity)
    {
        entity.ToTable("credentials");
        entity.HasKey(row => row.Id);
        entity.HasIndex(row => new { row.TenantId, row.Id });
        entity.Property(row => row.KeyHash).HasMaxLength(64).IsRequired();
        entity.HasOne<CompanyAccount>().WithMany().HasForeignKey(row => row.TenantId).OnDelete(DeleteBehavior.Restrict);
    }
}
