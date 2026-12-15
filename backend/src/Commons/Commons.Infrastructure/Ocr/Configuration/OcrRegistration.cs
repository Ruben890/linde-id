using Amazon;
using Amazon.Textract;
using Commons.Infrastructure.Ocr.Adapters;
using Commons.Infrastructure.Ocr.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace Commons.Infrastructure.Ocr.Configuration;

public static class OcrRegistration
{
    public static void AddAwsTextractOcr(this IServiceCollection services, string regionName)
    {
        var region = RegionEndpoint.EnumerableAllRegions.FirstOrDefault(candidate =>
            string.Equals(candidate.SystemName, regionName, StringComparison.Ordinal));
        if (region is null)
        {
            throw new InvalidOperationException("A supported AWS region is required for Textract.");
        }

        services.AddSingleton<IAmazonTextract>(_ => new AmazonTextractClient(new AmazonTextractConfig
        {
            RegionEndpoint = region,
            MaxErrorRetry = 0,
            LogResponse = false,
            LogMetrics = false
        }));

        services.AddSingleton<IOcrLayoutReader, AwsTextractLineReader>();
    }
}
