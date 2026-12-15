using Company.Domain.Entities;
using Company.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Company.Infrastructure.Persistence.Configurations;

internal sealed class CompanyAccountConfiguration : IEntityTypeConfiguration<CompanyAccount>
{
    public void Configure(EntityTypeBuilder<CompanyAccount> entity)
    {
        entity.ToTable("tenants");
        entity.HasKey(row => row.Id);
        entity.HasOne(row => row.Application).WithMany().HasForeignKey(row => row.AppId).OnDelete(DeleteBehavior.Restrict);
        entity.HasIndex(row => new { row.AppId, row.Environment }).IsUnique();
        entity.Property(row => row.DocumentPolicy).HasColumnType("jsonb");
        entity.Property(row => row.Environment).HasConversion<int>();
        entity.Property(row => row.Lifetime).HasConversion(value => value.Minutes, value => new SessionLifetime(value));
    }
}
