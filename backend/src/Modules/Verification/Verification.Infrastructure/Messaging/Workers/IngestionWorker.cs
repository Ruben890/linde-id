using System.Diagnostics;
using Commons.Infrastructure.Observability.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Verification.Infrastructure.Messaging.Services;
namespace Verification.Infrastructure.Messaging.Workers;

public sealed class IngestionWorker(IServiceScopeFactory scopes, ILogger<IngestionWorker> logger, ILoggerFactory loggerFactory) : BackgroundService
{
    private readonly ILogger operations = loggerFactory.CreateLogger(PlatformDiagnostics.SourceName);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var started = Stopwatch.GetTimestamp();
            var success = false;
            var worked = false;
            using var activity = PlatformDiagnostics.Activities.StartActivity("ingestion.poll");
            try
            {
                using var scope = scopes.CreateScope();
                worked = await scope.ServiceProvider.GetRequiredService<NotificationPump>().RunOnceAsync(stoppingToken);
                worked |= await scope.ServiceProvider.GetRequiredService<OutboxRelay>().RunOnceAsync(stoppingToken);
                success = true;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception)
            {
                logger.LogWarning("INGESTION_DEPENDENCY_UNAVAILABLE");
            }
            finally
            {
                activity?.SetStatus(success ? ActivityStatusCode.Ok : ActivityStatusCode.Error);
                PlatformDiagnostics.Record("ingestion.poll", started, success);
                if (worked || !success)
                {
                    operations.LogInformation("operation.completed");
                }
                activity?.Stop();
            }
            await Task.Delay(TimeSpan.FromMilliseconds(250 + Random.Shared.Next(250)), stoppingToken);
        }
    }
}
