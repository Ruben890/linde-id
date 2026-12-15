using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Commons.Infrastructure.Messaging.Persistence.Entities;
namespace Commons.Infrastructure.Messaging.Persistence.Configurations;

public sealed class OutboxRowConfiguration : IEntityTypeConfiguration<OutboxRow>
{
    public void Configure(EntityTypeBuilder<OutboxRow> builder)
    {
        builder.ToTable("outbox", "verification");
        builder.HasKey(row => row.Id);
        builder.Property(row => row.Topic).HasMaxLength(64);
        builder.Property(row => row.Payload).HasColumnType("jsonb");
        builder.HasIndex(row => new { row.Status, row.AvailableAt });
    }
}
