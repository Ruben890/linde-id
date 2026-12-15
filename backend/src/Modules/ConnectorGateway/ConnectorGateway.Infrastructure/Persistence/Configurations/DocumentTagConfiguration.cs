using ConnectorGateway.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConnectorGateway.Infrastructure.Persistence.Configurations;

internal sealed class DocumentTagConfiguration : IEntityTypeConfiguration<DocumentTag>
{
    public void Configure(EntityTypeBuilder<DocumentTag> entity)
    {
        entity.ToTable("document_tags", "gateway");
        entity.HasKey(row => row.Id);
        entity.Property(row => row.Id).HasMaxLength(64);
        entity.Property(row => row.IssuingCountryAlpha3).HasMaxLength(3);
        entity.Property(row => row.DocumentKind).HasConversion<int>();
        entity.Property(row => row.Profile).HasMaxLength(64);
        entity.Property(row => row.ProfileName).HasMaxLength(120);
        entity.Property(row => row.Side).HasConversion<int>();
    }
}
