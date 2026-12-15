using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Verification.Infrastructure.Persistence.Entities.Events;
namespace Verification.Infrastructure.Persistence.Configurations.Events;

public sealed class SessionEventRowConfiguration : IEntityTypeConfiguration<SessionEventRow>
{
    public void Configure(EntityTypeBuilder<SessionEventRow> builder)
    {
        builder.ToTable("session_events");
        builder.HasKey(row => row.Sequence);
        builder.Property(row => row.Sequence).UseIdentityAlwaysColumn();
        builder.Property(row => row.EventType).HasMaxLength(64);
        builder.Property(row => row.Side).HasConversion<string>().HasMaxLength(16);
        builder.Property(row => row.Reason).HasConversion<string>().HasMaxLength(40);
        builder.Property(row => row.Action).HasConversion<string>().HasMaxLength(32);
        builder.HasIndex(row => new { row.TenantId, row.VerificationId, row.Sequence });
    }
}
