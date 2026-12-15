using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Documents.Infrastructure.Persistence.Entities;

namespace Documents.Infrastructure.Persistence.Configurations;

public sealed class TenantAccessConfiguration : IEntityTypeConfiguration<TenantAccess>
{
    public void Configure(EntityTypeBuilder<TenantAccess> builder)
    {
        builder.ToTable("tenants", "tenancy", table => table.ExcludeFromMigrations());
        builder.HasKey(row => row.Id);

    }
}
