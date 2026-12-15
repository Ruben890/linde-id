using Auth.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Auth.Infrastructure.Persistence.Configurations;

internal sealed class AuthenticationAuditConfiguration : IEntityTypeConfiguration<AuthenticationAudit>
{
    public void Configure(EntityTypeBuilder<AuthenticationAudit> entity)
    {
        entity.ToTable("operations", "administration");
        entity.HasKey(row => new { row.ActorId, row.KeyHash });
    }
}
