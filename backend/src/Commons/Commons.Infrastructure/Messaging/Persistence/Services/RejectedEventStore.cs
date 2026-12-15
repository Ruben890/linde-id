using Commons.Infrastructure.Messaging.Persistence.Entities;
using Commons.Application.DTOs.Messaging;
using Microsoft.EntityFrameworkCore;


namespace Commons.Infrastructure.Messaging.Persistence.Services;

public sealed class RejectedEventStore<TContext>(TContext database) where TContext : DbContext
{
    public async Task RecordAsync(EventPosition position, CancellationToken token)
    {
        if (await database.Set<DeadLetterRow>().AnyAsync(row => row.Topic == position.Topic &&
            row.Partition == position.Partition && row.Offset == position.Offset, token))
        {
            return;
        }
        database.Add(new DeadLetterRow
        {
            Id = Guid.NewGuid(),
            Topic = position.Topic,
            Partition = position.Partition,
            Offset = position.Offset,
            Code = "EVENT_REJECTED",
            OccurredAt = DateTimeOffset.UtcNow
        });
        await database.SaveChangesAsync(token);
    }
}
