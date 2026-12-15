using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Verification.Infrastructure.Persistence.Entities.Events;
namespace Verification.Infrastructure.Persistence.Configurations.Events;

public sealed class NotificationRowConfiguration : IEntityTypeConfiguration<NotificationRow>
{
    public void Configure(EntityTypeBuilder<NotificationRow> builder)
    {
        builder.ToTable("object_notifications");
        builder.HasKey(row => row.Id);
        builder.HasIndex(row => new { row.Status, row.AvailableAt });
    }
}
