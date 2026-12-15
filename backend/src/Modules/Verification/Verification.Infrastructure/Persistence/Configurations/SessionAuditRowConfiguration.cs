using Verification.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Verification.Infrastructure.Persistence.Configurations;

internal sealed class SessionAuditRowConfiguration : IEntityTypeConfiguration<SessionAuditRow>
{
    public void Configure(EntityTypeBuilder<SessionAuditRow> entity)
    {
        entity.ToTable("audit");
        entity.HasKey(row => row.Id);
        entity.HasIndex(row => new { row.TenantId, row.VerificationId, row.Version });
    }
}
