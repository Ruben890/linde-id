using Company.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Company.Infrastructure.Persistence.Configurations;

internal sealed class CompanyAuditRowConfiguration : IEntityTypeConfiguration<CompanyAuditRow>
{
    public void Configure(EntityTypeBuilder<CompanyAuditRow> entity)
    {
        entity.ToTable("audit");
        entity.HasKey(row => row.Id);
        entity.HasIndex(row => new { row.TenantId, row.OccurredAt });
    }
}
