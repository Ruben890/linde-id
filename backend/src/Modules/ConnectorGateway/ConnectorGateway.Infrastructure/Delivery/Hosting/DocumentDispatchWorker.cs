using Commons.Contracts.Documents.Enums;
using Commons.Contracts.Connector.V1;
using Commons.Contracts.Documents.Events;
using Commons.Contracts.Documents.Interfaces;
using ConnectorGateway.Application.Configuration;
using ConnectorGateway.Application.Enums;
using ConnectorGateway.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ConnectorGateway.Infrastructure.Delivery.Hosting;

public sealed class DocumentDispatchWorker(IDocumentDispatchQueue queue, IDocumentObservationDelivery delivery,
    IServiceScopeFactory scopes, DocumentDispatchOptions options, ILogger<DocumentDispatchWorker> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.WhenAll(Enumerable.Range(0, options.Concurrency).Select(_ => ConsumeAsync(stoppingToken)));

    private static DocumentProgressUpdate Update(DocumentScanned document, DocumentProgressStage stage) =>
        new(Guid.Parse(document.TenantId), Guid.Parse(document.VerificationId), Guid.Parse(document.CaptureId),
            Guid.Parse(document.CorrelationId), checked((int)document.AttemptNumber), stage, stage switch
            {
                DocumentProgressStage.CompanyRejected => DocumentFailureReason.SOURCE_REJECTED,
                DocumentProgressStage.CompanyUnavailable => DocumentFailureReason.VALIDATION_UNAVAILABLE,
                _ => null
            });

    private async Task ReportAsync(DocumentScanned document, DocumentProgressStage stage, CancellationToken cancellationToken)
    {
        // Each stage reads current session state; never retain an EF entity across external delivery.
        using var scope = scopes.CreateScope();
        var progress = scope.ServiceProvider.GetService<IDocumentProgressSink>();
        if (progress is not null)
        {
            await progress.ReportAsync(Update(document, stage), cancellationToken);
        }
    }

    private async Task ConsumeAsync(CancellationToken stoppingToken)
    {
        await foreach (var document in queue.ReadAllAsync(stoppingToken))
        {
            var tenant = Guid.Parse(document.TenantId);
            var id = Guid.Parse(document.EventId);
            var status = ObservationDispatchStatus.NotDelivered;
            var verification = DocumentVerificationStatus.Unavailable;
            try
            {
                using var scope = scopes.CreateScope();
                var queries = scope.ServiceProvider.GetRequiredService<IDocumentObservationQueries>();
                if (!await queries.IsObservationCurrentAsync(document, stoppingToken))
                {
                    status = ObservationDispatchStatus.Cancelled;
                }
                else
                {
                    await ReportAsync(document, DocumentProgressStage.Received, stoppingToken);
                    await ReportAsync(document, DocumentProgressStage.CompanyPending, stoppingToken);
                    var connector = delivery.FindTarget(tenant) ?? await queries.FindObserverTargetAsync(tenant, stoppingToken);
                    if (connector.HasValue && await delivery.DeliverAsync(connector.Value, document, stoppingToken))
                    {
                        status = ObservationDispatchStatus.Delivered;
                        verification = delivery.FindOutcome(tenant, connector.Value, id);
                    }
                    var stage = verification switch
                    {
                        DocumentVerificationStatus.VerifiedAgainstSource => DocumentProgressStage.CompanyMatched,
                        DocumentVerificationStatus.NotValid => DocumentProgressStage.CompanyRejected,
                        _ => DocumentProgressStage.CompanyUnavailable
                    };
                    await ReportAsync(document, stage, stoppingToken);
                    logger.LogInformation("DOCUMENT_DELIVERY_FINISHED Status={Status} Verification={Verification}", status, verification);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                status = ObservationDispatchStatus.Cancelled;
            }
            catch (Exception)
            {
                logger.LogWarning("DOCUMENT_DELIVERY_FAILED");
            }
            finally
            {
                queue.Complete(tenant, id, status, verification);
            }
        }
    }
}
