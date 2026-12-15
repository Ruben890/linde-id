namespace Verification.Infrastructure.Liveness.Rekognition;

public sealed class RekognitionStreamingCredentials(string accessKeyId, string secretAccessKey, string sessionToken)
{
    public string AccessKeyId { get; } = accessKeyId;

    public string SecretAccessKey { get; } = secretAccessKey;

    public string SessionToken { get; } = sessionToken;
}
