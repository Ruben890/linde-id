using Amazon.Rekognition;
using Amazon.Rekognition.Model;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Verification.Application.DTOs.Liveness;
using Verification.Application.Enums;
using Verification.Application.Interfaces.Liveness;
using Verification.Infrastructure.Configuration.Options;

namespace Verification.Infrastructure.Liveness.Rekognition;

public sealed class RekognitionLivenessProvider(IAmazonRekognition client, RekognitionFaceThresholds thresholds,
    IOptions<RekognitionLivenessOptions> options, ILogger<RekognitionLivenessProvider>? logger = null)
    : IFaceLivenessProvider
{
    private readonly float minimumConfidence =
        RekognitionFaceThresholds.Validate(thresholds.LivenessConfidence, nameof(thresholds.LivenessConfidence));

    public async Task<string> CreateAsync(string requestId, CancellationToken token)
    {
        var result = await client.CreateFaceLivenessSessionAsync(new CreateFaceLivenessSessionRequest
        {
            ClientRequestToken = requestId,
            Settings = new CreateFaceLivenessSessionRequestSettings
            {
                AuditImagesLimit = 0,
                ChallengePreferences = [new ChallengePreference
                {
                    Type = options.Value.EnableLightChallenge
                        ? ChallengeType.FaceMovementAndLightChallenge
                        : ChallengeType.FaceMovementChallenge
                }]
            }
        }, token);
        return result.SessionId ?? throw new InvalidOperationException("Liveness session identifier unavailable.");
    }

    public async Task<FaceLivenessEvidence> GetEvidenceAsync(string providerSessionId, CancellationToken token)
    {
        var result = await client.GetFaceLivenessSessionResultsAsync(
            new GetFaceLivenessSessionResultsRequest { SessionId = providerSessionId }, token);
        using var reference = result.ReferenceImage?.Bytes;
        try
        {
            if (result.Status == LivenessSessionStatus.CREATED || result.Status == LivenessSessionStatus.IN_PROGRESS)
            {
                return new FaceLivenessEvidence(FaceLivenessStatus.Pending);
            }

            if (result.Status != LivenessSessionStatus.SUCCEEDED)
            {
                logger?.LogInformation("face.liveness.provider_not_succeeded {ProviderStatus}", result.Status?.Value);
                return new FaceLivenessEvidence(FaceLivenessStatus.Failed);
            }

            if (result.Confidence is not { } confidence || !float.IsFinite(confidence) || confidence < minimumConfidence)
            {
                logger?.LogInformation("face.liveness.confidence_not_accepted");
                return new FaceLivenessEvidence(FaceLivenessStatus.Failed);
            }

            if (reference is not { Length: > 0 })
            {
                logger?.LogInformation("face.liveness.reference_missing");
                return new FaceLivenessEvidence(FaceLivenessStatus.Failed);
            }

            if (result.ReferenceImage?.BoundingBox is not { } boundingBox)
            {
                return new FaceLivenessEvidence(FaceLivenessStatus.Passed, reference.ToArray());
            }

            var portrait = RekognitionFaceCrop.ReferenceBounds(boundingBox) is { } bounds
                ? RekognitionFaceCrop.Encode(reference, bounds)
                : null;
            if (portrait is not { Length: > 0 })
            {
                logger?.LogInformation("face.liveness.reference_crop_failed");
                reference.Position = 0;
                var detected = await client.DetectFacesAsync(new DetectFacesRequest
                {
                    Image = new Image { Bytes = reference }
                }, token);
                if (detected.FaceDetails is not { Count: 1 })
                {
                    logger?.LogInformation("face.liveness.reference_ambiguous");
                    return new FaceLivenessEvidence(FaceLivenessStatus.Failed);
                }

                logger?.LogInformation("face.liveness.single_reference_face_confirmed");
                return new FaceLivenessEvidence(FaceLivenessStatus.Passed, reference.ToArray());
            }

            logger?.LogInformation("face.liveness.reference_cropped");
            return new FaceLivenessEvidence(FaceLivenessStatus.Passed, portrait);
        }
        finally
        {
            if (reference?.TryGetBuffer(out var buffer) == true)
            {
                System.Security.Cryptography.CryptographicOperations.ZeroMemory(buffer.AsSpan());
            }
        }
    }
}
