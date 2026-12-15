using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Verification.Domain.Entities.Scanner;

namespace Verification.Infrastructure.Persistence.Configurations.Scanner;

public sealed class ScannerGrantConfiguration : IEntityTypeConfiguration<ScannerGrant>
{
    public void Configure(EntityTypeBuilder<ScannerGrant> builder)
    {
        builder.ToTable("scanner_grants");
        builder.Property(row => row.DocumentProfile).HasConversion<string>().HasMaxLength(16);
        builder.HasKey(row => row.Id);
        builder.Property(row => row.Kind).HasConversion<string>().HasMaxLength(16);
        builder.Property(row => row.SecretHash).HasMaxLength(64);
        builder.Property(row => row.KeyHash).HasMaxLength(64);
        builder.Property(row => row.RedemptionHash).HasMaxLength(64);
        builder.HasIndex(row => row.SecretHash).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.Kind, row.KeyHash }).IsUnique();
    }
}
