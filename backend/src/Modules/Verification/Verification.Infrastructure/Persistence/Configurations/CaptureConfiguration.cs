using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Verification.Domain.Entities.Captures;
namespace Verification.Infrastructure.Persistence.Configurations;

public sealed class CaptureConfiguration : IEntityTypeConfiguration<Capture>
{
    public void Configure(EntityTypeBuilder<Capture> builder)
    {
        builder.ToTable("captures");
        builder.HasKey(row => new { row.TenantId, row.Id });
        builder.Property(row => row.Side).HasConversion<string>().HasMaxLength(16);
        builder.Property(row => row.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(row => row.Sha256).HasMaxLength(64);
        builder.Property(row => row.KeyHash).HasMaxLength(64);
        builder.Property(row => row.RequestHash).HasMaxLength(64);
        builder.Property(row => row.ContentType).HasMaxLength(64);
        builder.Property(row => row.Snapshot).HasMaxLength(128);
        builder.HasIndex(row => row.BlobId).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.KeyHash }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.VerificationId, row.AttemptNumber, row.Side, row.Revision }).IsUnique();
    }
}
