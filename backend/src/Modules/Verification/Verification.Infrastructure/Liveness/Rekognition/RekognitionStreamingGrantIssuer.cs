using Amazon.SecurityToken;
using Amazon.SecurityToken.Model;
using Microsoft.Extensions.Options;
using Verification.Infrastructure.Configuration.Options;

namespace Verification.Infrastructure.Liveness.Rekognition;

public sealed class RekognitionStreamingGrantIssuer(IAmazonSecurityTokenService sts,
    IOptions<RekognitionLivenessOptions> options)
{
    public async Task<RekognitionStreamingGrant> IssueAsync(CancellationToken token)
    {
        var config = options.Value;
        var response = await sts.AssumeRoleAsync(new AssumeRoleRequest
        {
            RoleArn = config.StreamingRoleArn,
            RoleSessionName = $"scanner-liveness-{Guid.NewGuid():N}",
            DurationSeconds = 900,
            Policy = """
                {"Version":"2012-10-17","Statement":[{"Effect":"Allow","Action":"rekognition:StartFaceLivenessSession","Resource":"*"}]}
                """
        }, token);
        var credentials = response.Credentials ?? throw new InvalidOperationException("Streaming credentials unavailable.");
        return new RekognitionStreamingGrant(config.Region,
            new RekognitionStreamingCredentials(credentials.AccessKeyId, credentials.SecretAccessKey, credentials.SessionToken),
            !config.EnableLightChallenge);
    }
}
