using System.Security.Cryptography;
using System.Text;
using Verification.Application.DTOs.Liveness;
using Verification.Application.Interfaces.Liveness;
using Verification.Domain.Entities;
using Verification.Domain.Enums;

namespace Verification.Application.Services.Liveness;

public sealed class FaceLivenessChallengeService(VerifiedDocumentCaptureReader documents,
    IFaceLivenessProvider provider, TimeProvider clock)
{
    /// <summary>Crea un desafío para el frente confirmado y el intento actual, con reintentos idempotentes.</summary>
    public async Task<BoundLivenessChallenge?> CreateAsync(VerificationSession session, Guid operationId,
        CancellationToken token)
    {
        if (operationId == Guid.Empty || !CanUseChallenge(session, clock.GetUtcNow()))
        {
            return null;
        }

        var front = await documents.FindFrontAsync(session, token);
        if (front?.Snapshot is null)
        {
            return null;
        }

        var tenantId = session.TenantId.Value;
        var verificationId = session.Id.Value;
        var attempt = session.CurrentAttempt;
        var requestId = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(
            $"{tenantId:N}:{verificationId:N}:{attempt}:{front.Id:N}:{operationId:N}")));
        var providerSessionId = await provider.CreateAsync(requestId, token);
        return new BoundLivenessChallenge(tenantId, verificationId, attempt, front.Id, providerSessionId);
    }

    internal static bool CanUseChallenge(VerificationSession session, DateTimeOffset now) =>
        session.ExpiresAt > now &&
        session.Status is SessionStatus.DOCUMENT_VALIDATING or SessionStatus.FACE_PENDING or SessionStatus.FACE_PROCESSING;
}
