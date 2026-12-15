namespace Verification.Infrastructure.Configuration.Options;

public sealed class RekognitionLivenessOptions
{
    public const string SectionName = "RekognitionLiveness";

    public bool Enabled { get; init; }

    public string Region { get; init; } = "us-east-1";

    public string Profile { get; init; } = string.Empty;

    public string StreamingRoleArn { get; init; } = string.Empty;

    public bool EnableLightChallenge { get; init; }

    public float LivenessConfidence { get; init; }

    public float FaceSimilarity { get; init; }

    public int TimeoutSeconds { get; init; } = 10;
}
