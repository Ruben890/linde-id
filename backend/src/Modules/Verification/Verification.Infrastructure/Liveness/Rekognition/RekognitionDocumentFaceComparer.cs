using System.Security.Cryptography;
using Amazon.Rekognition;
using Amazon.Rekognition.Model;
using Commons.Application.Storage;
using Microsoft.Extensions.Logging;
using Verification.Application.Interfaces.Liveness;
using Verification.Domain.Entities.Captures;
using Verification.Domain.Enums.Captures;
using Verification.Domain.Enums.Scanner;
using Verification.Infrastructure.Configuration.Options;

namespace Verification.Infrastructure.Liveness.Rekognition;

public sealed class RekognitionDocumentFaceComparer(IAmazonRekognition client, ICaptureObjectStorage objects,
    CaptureProcessingOptions storage, RekognitionFaceThresholds thresholds,
    ILogger<RekognitionDocumentFaceComparer> logger) : IDocumentFaceComparer
{
    private const int MaximumImageBytes = 5 * 1024 * 1024;

    private readonly float minimumSimilarity =
        RekognitionFaceThresholds.Validate(thresholds.FaceSimilarity, nameof(thresholds.FaceSimilarity));

    public async Task<bool> MatchesAsync(ScannerDocumentProfile profile, Capture verifiedFront,
        ReadOnlyMemory<byte> referenceImage,
        CancellationToken token)
    {
        if (verifiedFront.Side != CaptureSide.FRONT || verifiedFront.Status != CaptureStatus.ACCEPTED ||
            verifiedFront.Snapshot != objects.SnapshotVersion ||
            verifiedFront.Length is < 1 or > MaximumImageBytes ||
            referenceImage.Length is < 1 or > MaximumImageBytes)
        {
            logger.LogInformation("face.comparison.input_unavailable");
            return false;
        }

        var snapshot = await objects.OpenAsync(storage.Container, objects.SnapshotKey(verifiedFront.BlobId), token);
        await using var content = snapshot.Content;
        if (snapshot.Length != verifiedFront.Length)
        {
            logger.LogInformation("face.comparison.snapshot_length_mismatch");
            return false;
        }

        var documentBytes = new byte[(int)snapshot.Length];
        var referenceBytes = referenceImage.ToArray();
        byte[]? portraitBytes = null;
        try
        {
            await content.ReadExactlyAsync(documentBytes, token);
            using var document = new MemoryStream(documentBytes, writable: false);
            using var reference = new MemoryStream(referenceBytes, writable: false);
            var portrait = new Image { Bytes = document };
            var capturedFaces = await client.DetectFacesAsync(new DetectFacesRequest { Image = portrait }, token);
            if (profile == ScannerDocumentProfile.NATIONAL_ID && capturedFaces.FaceDetails is { Count: > 1 } faces &&
                RekognitionCardPortrait.FindBounds(faces) is { } bounds)
            {
                portraitBytes = RekognitionFaceCrop.Encode(document, bounds);
            }

            using var crop = portraitBytes is { Length: > 0 and <= MaximumImageBytes }
                ? new MemoryStream(portraitBytes, writable: false)
                : null;
            if (crop is not null)
            {
                portrait = new Image { Bytes = crop };
                var isolated = await client.DetectFacesAsync(new DetectFacesRequest { Image = portrait }, token);
                if (isolated.FaceDetails is not { Count: 1 })
                {
                    logger.LogInformation("face.comparison.ambiguous_cropped_portrait {FaceCount}",
                        isolated.FaceDetails?.Count ?? 0);
                    return false;
                }

                logger.LogInformation("face.comparison.primary_card_portrait_isolated");
                crop.Position = 0;
            }
            else if (capturedFaces.FaceDetails is { Count: 1 })
            {
                document.Position = 0;
            }
            else
            {
                logger.LogInformation("face.comparison.ambiguous_document_portrait {FaceCount}",
                    capturedFaces.FaceDetails?.Count ?? 0);
                return false;
            }

            var comparison = await client.CompareFacesAsync(new CompareFacesRequest
            {
                SourceImage = portrait,
                TargetImage = new Image { Bytes = reference },
                SimilarityThreshold = minimumSimilarity,
                QualityFilter = QualityFilter.AUTO
            }, token);
            var matched = comparison.UnmatchedFaces is null or { Count: 0 } &&
                comparison.FaceMatches is [{ Similarity: { } similarity }] &&
                float.IsFinite(similarity) && similarity >= minimumSimilarity;
            logger.LogInformation("face.comparison.checked {Matched} {MatchCount} {UnmatchedCount}",
                matched, comparison.FaceMatches?.Count ?? 0, comparison.UnmatchedFaces?.Count ?? 0);
            return matched;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(documentBytes);
            CryptographicOperations.ZeroMemory(referenceBytes);
            if (portraitBytes is not null)
            {
                CryptographicOperations.ZeroMemory(portraitBytes);
            }
        }
    }
}
