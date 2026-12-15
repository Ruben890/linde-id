using Verification.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Verification.Infrastructure.Persistence.Configurations;

internal sealed class IdempotencyRowConfiguration : IEntityTypeConfiguration<IdempotencyRow>
{
    public void Configure(EntityTypeBuilder<IdempotencyRow> entity)
    {
        entity.ToTable("idempotency");
        entity.HasKey(row => new { row.TenantId, row.Operation, row.KeyHash });
        entity.Property(row => row.KeyHash).HasMaxLength(64);
        entity.Property(row => row.RequestHash).HasMaxLength(64);
        entity.Property(row => row.ResponseJson).HasColumnType("jsonb");
    }
}
