using Amazon;
using Amazon.Rekognition;
using Amazon.Runtime;
using Amazon.Runtime.CredentialManagement;
using Amazon.SecurityToken;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Verification.Application.Interfaces.Liveness;
using Verification.Application.Services.Liveness;
using Verification.Infrastructure.Configuration.Options;
using Verification.Infrastructure.Liveness.Rekognition;

namespace Verification.Infrastructure.Configuration.Extensions;

public static class RekognitionLivenessRegistration
{
    public static void AddRekognitionLiveness(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(RekognitionLivenessOptions.SectionName);
        if (!section.GetValue<bool>(nameof(RekognitionLivenessOptions.Enabled)))
        {
            return;
        }

        services.AddOptions<RekognitionLivenessOptions>().Bind(section)
            .Validate(options => ResolveRegion(options.Region) is not null &&
                options.LivenessConfidence is > 0 and <= 100 &&
                options.FaceSimilarity is > 0 and <= 100 &&
                IsRoleArn(options.StreamingRoleArn) &&
                options.TimeoutSeconds is >= 1 and <= 30, "Invalid Rekognition liveness configuration.")
            .ValidateOnStart();
        services.AddSingleton(provider =>
        {
            var settings = provider.GetRequiredService<IOptions<RekognitionLivenessOptions>>().Value;
            return new RekognitionFaceThresholds(settings.LivenessConfidence, settings.FaceSimilarity);
        });
        services.AddSingleton<IAmazonRekognition>(provider =>
        {
            var settings = provider.GetRequiredService<IOptions<RekognitionLivenessOptions>>().Value;
            return new AmazonRekognitionClient(ResolveCredentials(settings.Profile), new AmazonRekognitionConfig
            {
                RegionEndpoint = ResolveRegion(settings.Region),
                MaxErrorRetry = 0,
                Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds),
                LogResponse = false,
                LogMetrics = false
            });
        });
        services.AddSingleton<IAmazonSecurityTokenService>(provider =>
        {
            var settings = provider.GetRequiredService<IOptions<RekognitionLivenessOptions>>().Value;
            return new AmazonSecurityTokenServiceClient(ResolveCredentials(settings.Profile),
                new AmazonSecurityTokenServiceConfig
                {
                    RegionEndpoint = ResolveRegion(settings.Region),
                    MaxErrorRetry = 0,
                    Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds),
                    LogResponse = false,
                    LogMetrics = false
                });
        });
        services.AddScoped<RekognitionStreamingGrantIssuer>();
        services.AddScoped<IFaceLivenessProvider, RekognitionLivenessProvider>();
        services.AddScoped<IDocumentFaceComparer, RekognitionDocumentFaceComparer>();
        services.AddScoped<FaceLivenessChallengeService>();
        services.AddScoped<FacialVerificationEvaluator>();
    }

    private static RegionEndpoint? ResolveRegion(string region) =>
        RegionEndpoint.EnumerableAllRegions.FirstOrDefault(candidate =>
            string.Equals(candidate.SystemName, region, StringComparison.Ordinal));

    private static bool IsRoleArn(string value) =>
        Arn.TryParse(value, out var arn) && arn.Service == "iam" &&
        arn.Resource.StartsWith("role/", StringComparison.Ordinal);

    private static AWSCredentials? ResolveCredentials(string profile)
    {
        if (string.IsNullOrWhiteSpace(profile))
        {
            return null;
        }

        return new CredentialProfileStoreChain().TryGetAWSCredentials(profile, out var credentials)
            ? credentials
            : throw new InvalidOperationException("Rekognition AWS profile not available.");
    }
}
