using Verification.Application.DTOs.Liveness;

namespace Verification.Application.Interfaces.Liveness;

public interface IFaceLivenessProvider
{
    Task<string> CreateAsync(string requestId, CancellationToken cancellationToken);

    Task<FaceLivenessEvidence> GetEvidenceAsync(string providerSessionId, CancellationToken cancellationToken);
}
