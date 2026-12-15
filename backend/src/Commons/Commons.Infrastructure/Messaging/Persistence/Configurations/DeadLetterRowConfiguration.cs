using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Commons.Infrastructure.Messaging.Persistence.Entities;
namespace Commons.Infrastructure.Messaging.Persistence.Configurations;

public sealed class DeadLetterRowConfiguration : IEntityTypeConfiguration<DeadLetterRow>
{
    public void Configure(EntityTypeBuilder<DeadLetterRow> builder)
    {
        builder.ToTable("dead_letters", "verification");
        builder.HasKey(row => row.Id);
        builder.Property(row => row.Topic).HasMaxLength(64);
        builder.Property(row => row.Code).HasMaxLength(64);
        builder.HasIndex(row => new { row.Topic, row.Partition, row.Offset }).IsUnique();
    }
}
