namespace Verification.Infrastructure.Liveness.Rekognition;

public sealed record RekognitionStreamingGrant(string Region, RekognitionStreamingCredentials Credentials,
    bool MovementOnly);
