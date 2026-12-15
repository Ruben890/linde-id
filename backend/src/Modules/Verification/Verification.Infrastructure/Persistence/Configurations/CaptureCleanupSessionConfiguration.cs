using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Verification.Infrastructure.Persistence.Entities;

namespace Verification.Infrastructure.Persistence.Configurations;

internal sealed class CaptureCleanupSessionConfiguration : IEntityTypeConfiguration<CaptureCleanupSession>
{
    public void Configure(EntityTypeBuilder<CaptureCleanupSession> entity)
    {
        // Read the existing sessions table with UUID types shared by capture and event rows.
        entity.ToView("sessions", "verification");
        entity.HasNoKey();
        entity.Property(row => row.Status).HasConversion<string>();
    }
}
