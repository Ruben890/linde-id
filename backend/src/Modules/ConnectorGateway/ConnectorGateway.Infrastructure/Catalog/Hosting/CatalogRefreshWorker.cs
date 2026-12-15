using ConnectorGateway.Application.Interfaces;
using ConnectorGateway.Application.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ConnectorGateway.Infrastructure.Catalog.Hosting;

public sealed class CatalogRefreshWorker(ICountryCatalog catalog, ILogger<CatalogRefreshWorker> logger, CountryCatalogOptions options) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await catalog.RefreshAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception)
            {
                logger.LogWarning("Country catalog refresh unavailable; retained last known snapshot.");
            }

            await Task.Delay(TimeSpan.FromSeconds(options.RefreshCheckSeconds), stoppingToken);
        }
    }
}
