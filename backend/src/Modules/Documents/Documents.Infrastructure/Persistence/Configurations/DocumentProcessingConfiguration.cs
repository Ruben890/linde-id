using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Documents.Infrastructure.Persistence.Entities;

namespace Documents.Infrastructure.Persistence.Configurations;

public sealed class DocumentProcessingConfiguration : IEntityTypeConfiguration<DocumentProcessingRow>
{
    public void Configure(EntityTypeBuilder<DocumentProcessingRow> builder)
    {
        builder.ToTable("processing");
        builder.HasKey(row => new { row.TenantId, row.EventId });
        builder.Property(row => row.Fingerprint).HasMaxLength(64);
        builder.Property(row => row.Extraction).HasConversion<string>().HasMaxLength(32);
        builder.Property(row => row.Delivery).HasConversion<string>().HasMaxLength(32);
        builder.Property(row => row.Comparison).HasConversion<string>().HasMaxLength(32);
        builder.Property(row => row.Reason).HasConversion<string>().HasMaxLength(40);
        builder.Property(row => row.Outcome).HasConversion<string>().HasMaxLength(32);
    }
}
