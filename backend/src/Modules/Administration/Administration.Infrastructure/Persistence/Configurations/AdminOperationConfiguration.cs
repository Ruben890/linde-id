using Administration.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Administration.Infrastructure.Persistence.Configurations;
internal sealed class AdminOperationConfiguration : IEntityTypeConfiguration<AdminOperation>
{
    public void Configure(EntityTypeBuilder<AdminOperation> entity)
    {
        entity.ToTable("operations", "administration");
        entity.HasKey(row => new { row.ActorId, row.KeyHash });
    }
}
