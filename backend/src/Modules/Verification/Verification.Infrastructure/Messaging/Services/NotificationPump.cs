using Polly.CircuitBreaker;
using Verification.Infrastructure.Configuration.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Verification.Application.Exceptions.Storage;
using Verification.Application.Services.Captures;
using Verification.Infrastructure.Messaging.Enums;
using Verification.Infrastructure.Persistence.Contexts;
using Verification.Infrastructure.Persistence.Entities.Events;
using Verification.Infrastructure.Persistence.Repositories;
namespace Verification.Infrastructure.Messaging.Services;

public sealed class NotificationPump(DeliveryLeaseRepository leases, VerificationDbContext database, IServiceScopeFactory scopes, CaptureProcessingOptions options)
{
    public async Task<bool> RunOnceAsync(CancellationToken cancellationToken)
    {
        var lease = await leases.ClaimAsync(DeliveryQueue.Notifications, cancellationToken);
        if (lease is null)
        {
            return false;
        }
        var notification = await database.Set<NotificationRow>().AsNoTracking().SingleAsync(row => row.Id == lease.Id, cancellationToken);
        var success = false;
        var permanent = false;
        try
        {
            using var scope = scopes.CreateScope();
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            deadline.CancelAfter(TimeSpan.FromSeconds(options.NotificationTimeoutSeconds));
            await scope.ServiceProvider.GetRequiredService<CaptureIngestionService>().IngestAsync(notification.BlobId, deadline.Token);
            success = true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (BrokenCircuitException)
        {
            await leases.DeferAsync(DeliveryQueue.Notifications, lease, cancellationToken);
            return true;
        }
        catch (InvalidUploadException)
        {
            permanent = true;
        }
        catch (Exception)
        {
            /* Retry without logging object URLs, payload or exception details. */
        }
        await leases.FinishAsync(DeliveryQueue.Notifications, lease, success, permanent, cancellationToken);
        return true;
    }
}
