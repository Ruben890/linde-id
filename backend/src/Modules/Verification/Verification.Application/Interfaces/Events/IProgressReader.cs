using Verification.Application.DTOs.Events;
namespace Verification.Application.Interfaces.Events;

public interface IProgressReader
{
    Task<DateTimeOffset?> SessionExpiryAsync(Guid tenantId, Guid verificationId, CancellationToken cancellationToken);

    Task<long> LatestAsync(Guid tenantId, Guid verificationId, CancellationToken cancellationToken);

    Task<IReadOnlyList<SessionProgress>> ReadAsync(Guid tenantId, Guid verificationId, long after, CancellationToken cancellationToken);
}
