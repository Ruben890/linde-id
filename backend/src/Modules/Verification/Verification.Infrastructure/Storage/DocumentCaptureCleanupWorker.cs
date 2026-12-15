using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Verification.Infrastructure.Storage;

public sealed class DocumentCaptureCleanupWorker(IServiceScopeFactory scopes, TimeProvider clock,
    ILogger<DocumentCaptureCleanupWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15), clock);
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var failures = await scope.ServiceProvider.GetRequiredService<DocumentCaptureCleanup>().SweepAsync(stoppingToken);
                if (failures > 0)
                {
                    logger.LogWarning("Closed-attempt capture cleanup will retry {Failures} storage failures.", failures);
                }
            }
            catch (Exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Closed-attempt capture cleanup is unavailable; the next sweep will retry.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
