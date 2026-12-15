using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Verification.Application.Interfaces.Persistence;
using Verification.Application.Interfaces.Storage;
using Verification.Infrastructure.Configuration.Options;
using Verification.Infrastructure.Persistence.Contexts;
using Verification.Infrastructure.Persistence.Entities.Events;

namespace Verification.Infrastructure.Storage;

internal sealed class UploadNotificationQueue(VerificationDbContext database, ISessionOperationStore operations,
    CaptureProcessingOptions options, TimeProvider clock) : IUploadNotificationQueue
{
    public bool IsAuthorized(string key) =>
        key.Length <= 256 && CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(options.WebhookKey));

    public async Task EnqueueAsync(Guid notificationId, string bucket, string key, CancellationToken cancellationToken)
    {
        if (notificationId == Guid.Empty || bucket != options.Container || !Guid.TryParseExact(key, "N", out var blobId))
        {
            throw new ArgumentException("Unsupported capture notification.");
        }

        await operations.BeginAsync(Guid.Empty, $"notification:{notificationId:N}", cancellationToken);
        var existing = await database.Set<NotificationRow>()
            .SingleOrDefaultAsync(row => row.Id == notificationId, cancellationToken);
        if (existing is not null)
        {
            if (existing.BlobId != blobId)
            {
                throw new ArgumentException("Notification identity conflict.");
            }

            return;
        }

        database.Set<NotificationRow>().Add(new NotificationRow
        {
            Id = notificationId,
            BlobId = blobId,
            AvailableAt = clock.GetUtcNow()
        });
        await operations.CommitAsync(cancellationToken);
    }
}
