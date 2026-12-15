using Commons.Infrastructure.Messaging.Persistence.Entities;
using Polly.CircuitBreaker;
using Commons.Application.Interfaces.Messaging;
using Commons.Infrastructure.Messaging.Kafka.Exceptions;
using Microsoft.EntityFrameworkCore;
using Verification.Infrastructure.Messaging.Enums;
using Verification.Infrastructure.Persistence.Contexts;
using Verification.Infrastructure.Persistence.Repositories;
namespace Verification.Infrastructure.Messaging.Services;

public sealed class OutboxRelay(DeliveryLeaseRepository leases, VerificationDbContext database, IEventPublisher producer)
{
    public async Task<bool> RunOnceAsync(CancellationToken cancellationToken)
    {
        var lease = await leases.ClaimAsync(DeliveryQueue.Outbox, cancellationToken);
        if (lease is null)
        {
            return false;
        }
        var row = await database.Set<OutboxRow>().AsNoTracking().SingleAsync(item => item.Id == lease.Id, cancellationToken);
        var success = false;
        try
        {
            await producer.PublishJsonAsync(row.Topic, $"{row.TenantId:N}:{row.VerificationId:N}", row.Payload, cancellationToken);
            success = true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (BrokenCircuitException)
        {
            await leases.DeferAsync(DeliveryQueue.Outbox, lease, cancellationToken);
            return true;
        }
        catch (EventPublishException)
        {
            /* A missing acknowledgement is retryable; consumers deduplicate. */
        }
        await leases.FinishAsync(DeliveryQueue.Outbox, lease, success, false, cancellationToken);
        return true;
    }
}
