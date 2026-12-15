using Auth.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Auth.Infrastructure.Persistence.Configurations;

public sealed class AdministratorConfiguration : IEntityTypeConfiguration<Administrator>
{
    public void Configure(EntityTypeBuilder<Administrator> entity)
    {
        entity.ToTable("administrators", "administration");
        entity.HasKey(row => row.Id);
        entity.Property(row => row.LoginHash).HasMaxLength(100);
        entity.HasIndex(row => row.LoginHash).IsUnique();
        entity.Property(row => row.Version).IsConcurrencyToken();
    }
}
