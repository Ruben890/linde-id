using Verification.Domain.Entities.Captures;
namespace Verification.Application.Interfaces.Repositories;

public interface ICaptureRepository
{
    Task<Capture?> FindAsync(Guid tenantId, Guid captureId, CancellationToken cancellationToken);

    Task<Capture?> FindByBlobAsync(Guid blobId, CancellationToken cancellationToken);

    Task<Capture?> FindByKeyAsync(Guid tenantId, string keyHash, CancellationToken cancellationToken);

    Task<IReadOnlyList<Capture>> CurrentAsync(Guid tenantId, Guid verificationId, int attempt, CancellationToken cancellationToken);

    void Add(Capture capture);
}
