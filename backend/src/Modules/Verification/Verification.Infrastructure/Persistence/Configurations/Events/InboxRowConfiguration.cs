using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Verification.Infrastructure.Persistence.Entities.Events;
namespace Verification.Infrastructure.Persistence.Configurations.Events;

public sealed class InboxRowConfiguration : IEntityTypeConfiguration<InboxRow>
{
    public void Configure(EntityTypeBuilder<InboxRow> builder)
    {
        builder.ToTable("inbox");
        builder.HasKey(row => new { row.TenantId, row.EventId });
        builder.Property(row => row.Fingerprint).HasMaxLength(64);
    }
}
