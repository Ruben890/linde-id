using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Commons.Application.Storage;
using Commons.Infrastructure.Storage.S3;

namespace Commons.Infrastructure.Storage;

public static class CaptureObjectStorageRegistration
{
    public static void AddCaptureObjectStorage(this IServiceCollection services, IConfiguration configuration,
        bool localEmulator, string emulatorHost, int timeoutSeconds, int retries)
    {
        var options = configuration.GetSection(S3CaptureOptions.SectionName).Get<S3CaptureOptions>() ?? new();
        var region = RegionEndpoint.EnumerableAllRegions.FirstOrDefault(item => item.SystemName == options.Region)
            ?? throw new InvalidOperationException("Capture S3 region is invalid.");
        var settings = new AmazonS3Config
        {
            RegionEndpoint = region,
            Timeout = TimeSpan.FromSeconds(timeoutSeconds),
            MaxErrorRetry = retries,
            LogResponse = false,
            LogMetrics = false
        };
        if (localEmulator)
        {
            if (!Uri.TryCreate(options.Endpoint, UriKind.Absolute, out var endpoint) ||
                endpoint.Scheme != Uri.UriSchemeHttp ||
                (!endpoint.IsLoopback && !string.Equals(endpoint.Host, emulatorHost, StringComparison.OrdinalIgnoreCase)) ||
                endpoint.UserInfo.Length != 0 || endpoint.AbsolutePath != "/" || endpoint.Query.Length != 0 ||
                endpoint.Fragment.Length != 0)
            {
                throw new InvalidOperationException("Invalid local S3 endpoint.");
            }

            settings.ServiceURL = endpoint.GetLeftPart(UriPartial.Authority);
            settings.AuthenticationRegion = region.SystemName;
            settings.ForcePathStyle = true;
            services.TryAddSingleton<IAmazonS3>(_ => new AmazonS3Client(new BasicAWSCredentials("test", "test"), settings));
        }
        else
        {
            if (options.Endpoint.Length != 0)
            {
                throw new InvalidOperationException("Custom S3 endpoints are only available for local emulation.");
            }

            services.TryAddSingleton<IAmazonS3>(_ => new AmazonS3Client(settings));
        }
        services.TryAddSingleton<ICaptureObjectStorage>(provider =>
            new S3CaptureObjects(provider.GetRequiredService<IAmazonS3>(), localEmulator));
    }
}
