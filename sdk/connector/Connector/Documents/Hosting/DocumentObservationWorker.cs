using System.Security.Cryptography;
using Commons.Contracts.Connector.V1;
using LindeId.Connector.Abstractions;
using LindeId.Connector.Documents.DTOs;
using LindeId.Connector.Documents.Interfaces;
using LindeId.Connector.Documents.Mapping;
using LindeId.Connector.Documents.Queues;
using LindeId.Connector.Errors;
using Google.Protobuf;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LindeId.Connector.Documents.Hosting;

/// <summary>Ejecuta callbacks con concurrencia acotada y cancelación del host.</summary>
public sealed class DocumentObservationWorker(DocumentObservationQueue queue, IServiceScopeFactory scopes,
    ILogger<DocumentObservationWorker> logger, IHostApplicationLifetime lifetime, LindeId.Connector.Monitoring.ConnectorMonitor monitor,
    Microsoft.Extensions.Options.IOptions<LindeId.Connector.Configuration.DocumentObservationOptions> options) : BackgroundService
{
    /// <summary>Procesa observaciones con cancelación del host y callbacks acotados.</summary>
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.WhenAll(ObserveAsync(stoppingToken), ResultsAsync(stoppingToken));

    private async Task ObserveAsync(CancellationToken stoppingToken)
    {
        using var seen = new MemoryCache(new MemoryCacheOptions { SizeLimit = 1024 });
        await foreach (var source in queue.Incoming.Reader.ReadAllAsync(stoppingToken))
        {
            var acknowledgement = new DocumentObservationAcknowledgement { EventId = source.EventId };
            var fingerprint = Convert.ToHexString(SHA256.HashData(source.ToByteArray()));
            var cacheKey = (source.TenantId, source.EventId);
            if (seen.TryGetValue<(string Hash, DocumentObservationAcknowledgement Reply)>(cacheKey, out var previous))
            {
                await queue.Completed.Writer.WriteAsync(previous.Hash == fingerprint ? previous.Reply.Clone() : acknowledgement, stoppingToken);
                continue;
            }
            // Claim before calling company code. A duplicate must not repeat a non-idempotent issuer query.
            seen.Set(cacheKey, (fingerprint, acknowledgement), new MemoryCacheEntryOptions
            {
                Size = 1,
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
            });
            try
            {
                var document = DocumentObservationMapper.Map(source);
                using var deadline = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                deadline.CancelAfter(TimeSpan.FromSeconds(options.Value.TimeoutSeconds));
                using var scope = scopes.CreateScope();
                var observers = scope.ServiceProvider.GetServices<IDocumentScannedObserver>().ToArray();
                if (observers.Length == 0)
                {
                    throw new ConnectorConfigurationException("No document observer registered.");
                }
                var policy = scope.ServiceProvider.GetService<IDocumentAcceptancePolicy>();
                var acceptance = policy is null
                    ? new LindeId.Connector.Documents.Policies.DTOs.DocumentAcceptanceResult(
                        LindeId.Connector.Documents.Policies.Enums.DocumentAcceptanceDecision.NotEvaluated,
                        LindeId.Connector.Documents.Policies.Enums.DocumentAcceptanceReason.NotConfigured)
                    : await policy.EvaluateAsync(document, deadline.Token);
                foreach (var observer in observers)
                {
                    await observer.OnDocumentScannedAsync(document, acceptance, deadline.Token);
                }
                var issuer = scope.ServiceProvider.GetService<IDocumentIssuerBinding>();
                if (issuer is not null)
                {
                    acknowledgement.Attestation = await issuer.QueryAsync(document, deadline.Token);
                }
                deadline.Token.ThrowIfCancellationRequested();
                acknowledgement.Processed = true;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (ConnectorConfigurationException)
            {
                monitor.Set(LindeId.Connector.Monitoring.ConnectorStatus.Fatal, "DOCUMENT_MAPPER_CONFIGURATION_INVALID");
                logger.LogCritical("DOCUMENT_MAPPER_CONFIGURATION_INVALID");
                lifetime.StopApplication();
                return;
            }
            catch (Exception)
            {
                acknowledgement.Processed = true;
                acknowledgement.Attestation = new()
                {
                    Status = ValidationStatus.Unavailable
                };
                logger.LogWarning("DOCUMENT_OBSERVER_UNAVAILABLE");
            }
            await queue.Completed.Writer.WriteAsync(acknowledgement.Clone(), stoppingToken);
        }
    }

    private async Task ResultsAsync(CancellationToken stoppingToken)
    {
        await foreach (var result in queue.Results.Reader.ReadAllAsync(stoppingToken))
        {
            if (!Guid.TryParse(result.EventId, out var eventId) || !Enum.IsDefined(result.Status))
            {
                continue;
            }
            try
            {
                using var deadline = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                deadline.CancelAfter(TimeSpan.FromSeconds(options.Value.TimeoutSeconds));
                using var scope = scopes.CreateScope();
                foreach (var observer in scope.ServiceProvider.GetServices<IDocumentVerificationObserver>())
                {
                    await observer.OnDocumentVerifiedAsync(new DocumentVerificationResult(eventId, result.Status), deadline.Token);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception)
            {
                logger.LogWarning("DOCUMENT_RESULT_OBSERVER_FAILED");
            }
        }
    }
}
