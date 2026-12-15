using Verification.Domain.Entities;
using Verification.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Verification.Infrastructure.Persistence.Configurations;

internal sealed class VerificationSessionConfiguration : IEntityTypeConfiguration<VerificationSession>
{
    public void Configure(EntityTypeBuilder<VerificationSession> entity)
    {
        entity.ToTable("sessions");
        entity.HasKey(row => new { row.TenantId, row.Id });
        entity.Property(row => row.Id).HasConversion(id => id.Value, value => new VerificationId(value));
        entity.Property(row => row.TenantId).HasConversion(id => id.Value, value => new TenantId(value));
        entity.Property(row => row.ExternalReferenceHash).HasMaxLength(64).IsRequired();
        entity.Property(row => row.DocumentNumberHash).HasMaxLength(64);
        entity.Property(row => row.DocumentProfile).HasConversion<string>().HasMaxLength(16);
        entity.Property(row => row.Status).HasConversion<string>().HasMaxLength(32);
        entity.Property(row => row.Version).IsConcurrencyToken();
        entity.HasIndex(row => new { row.TenantId, row.ExternalReferenceHash }).IsUnique().HasFilter("\"IsActive\" = true");
        entity.HasIndex(row => new { row.IsActive, row.ExpiresAt });
    }
}
