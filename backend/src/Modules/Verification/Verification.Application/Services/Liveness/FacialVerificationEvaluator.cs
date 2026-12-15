using System.Security.Cryptography;
using Verification.Application.DTOs.Liveness;
using Verification.Application.Enums;
using Verification.Application.Interfaces.Liveness;
using Verification.Domain.Entities;

namespace Verification.Application.Services.Liveness;

public sealed class FacialVerificationEvaluator(VerifiedDocumentCaptureReader documents, IFaceLivenessProvider liveness,
    IDocumentFaceComparer faces, TimeProvider clock)
{
    /// <summary>Evalúa un desafío previamente vinculado por el servidor al intento y al frente validados.</summary>
    public async Task<FacialVerificationDecision> EvaluateAsync(VerificationSession session,
        BoundLivenessChallenge challenge, CancellationToken token)
    {
        if (challenge.TenantId != session.TenantId.Value || challenge.VerificationId != session.Id.Value ||
            challenge.AttemptNumber != session.CurrentAttempt ||
            !FaceLivenessChallengeService.CanUseChallenge(session, clock.GetUtcNow()))
        {
            return FacialVerificationDecision.Ineligible;
        }

        var front = await documents.FindFrontAsync(session, token);
        if (front is null || front.Id != challenge.FrontCaptureId || front.Snapshot is null ||
            session.DocumentProfile is not { } profile)
        {
            return FacialVerificationDecision.Ineligible;
        }

        var evidence = await liveness.GetEvidenceAsync(challenge.ProviderSessionId, token);
        var reference = evidence.ReferenceImage;
        try
        {
            if (evidence.Status == FaceLivenessStatus.Pending)
            {
                return FacialVerificationDecision.Pending;
            }

            if (evidence.Status != FaceLivenessStatus.Passed || reference is not { Length: > 0 })
            {
                return FacialVerificationDecision.RetryLiveness;
            }

            return await faces.MatchesAsync(profile, front, reference, token)
                ? FacialVerificationDecision.Passed
                : FacialVerificationDecision.FaceMismatch;
        }
        finally
        {
            if (reference is not null)
            {
                CryptographicOperations.ZeroMemory(reference);
            }
        }
    }
}
