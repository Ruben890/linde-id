namespace Verification.Infrastructure.Liveness.Rekognition;

public sealed record RekognitionFaceThresholds(float LivenessConfidence, float FaceSimilarity)
{
    internal static float Validate(float value, string name)
    {
        return float.IsFinite(value) && value is > 0 and <= 100
            ? value
            : throw new ArgumentOutOfRangeException(name);
    }
}
