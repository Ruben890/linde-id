namespace Verification.Application.Interfaces.Storage;

public interface IUploadNotificationQueue
{
    bool IsAuthorized(string key);

    Task EnqueueAsync(Guid notificationId, string bucket, string key, CancellationToken cancellationToken);
}
