using ConnectorGateway.Application.Configuration;
using Commons.Contracts.Connector.V1;
using ConnectorGateway.Application.DTOs;
using ConnectorGateway.Application.Interfaces;
using ConnectorGateway.Infrastructure.Delivery.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;

namespace ConnectorGateway.Infrastructure.Delivery.Services;

public sealed class DocumentObservationDelivery(DocumentDispatchOptions options,
    ILogger<DocumentObservationDelivery>? logger = null) : IDocumentObservationDelivery, IDisposable
{
    private readonly MemoryCache subscriptions = new(new MemoryCacheOptions { SizeLimit = options.SubscriptionCapacity });
    private readonly MemoryCache outcomes = new(new MemoryCacheOptions { SizeLimit = options.OutcomeCapacity });
    private readonly SemaphoreSlim capacity = new(options.DeliveryConcurrency);
    private readonly object registrationGate = new();
    private readonly ResiliencePipeline retry = new ResiliencePipelineBuilder().AddRetry(new RetryStrategyOptions
    {
        ShouldHandle = new PredicateBuilder().Handle<IOException>().Handle<BrokenCircuitException>(),
        MaxRetryAttempts = options.RetryAttempts,
        Delay = TimeSpan.FromMilliseconds(options.RetryDelayMilliseconds),
        BackoffType = DelayBackoffType.Exponential,
        UseJitter = true,
        MaxDelay = TimeSpan.FromMilliseconds(options.RetryMaximumDelayMilliseconds)
    }).Build();

    public Guid? FindTarget(Guid tenantId) => subscriptions.Keys
        .OfType<(Guid Tenant, Guid Connector)>()
        .Where(key => key.Tenant == tenantId && subscriptions.TryGetValue<ObservationSubscription>(key, out _))
        .Select(key => (Guid?)key.Connector)
        .OrderBy(id => id)
        .FirstOrDefault();

    public bool Subscribe(ConnectorIdentity identity)
    {
        var key = (identity.TenantId, identity.ConnectorId);
        lock (registrationGate)
        {
            if (!subscriptions.TryGetValue<ObservationSubscription>(key, out _))
            {
                subscriptions.Set(key, new ObservationSubscription(options), new MemoryCacheEntryOptions
                {
                    Size = 1,
                    SlidingExpiration = TimeSpan.FromSeconds(options.SubscriptionSeconds)
                });
            }
            return subscriptions.TryGetValue<ObservationSubscription>(key, out _);
        }
    }

    public DocumentScanned? Take(ConnectorIdentity identity)
    {
        if (!subscriptions.TryGetValue<ObservationSubscription>((identity.TenantId, identity.ConnectorId), out var subscription))
        {
            return null;
        }
        while (subscription!.Events.Reader.TryRead(out var message))
        {
            if (Guid.TryParse(message.EventId, out var id) && subscription.Pending.ContainsKey(id))
            {
                return message;
            }
        }
        return null;
    }

    public bool IsAwaitingAcknowledgement(ConnectorIdentity identity) =>
        subscriptions.TryGetValue<ObservationSubscription>((identity.TenantId, identity.ConnectorId), out var subscription) &&
        !subscription!.Pending.IsEmpty;

    public DocumentVerificationStatus Acknowledge(ConnectorIdentity identity, DocumentObservationAcknowledgement acknowledgement)
    {
        if (Guid.TryParse(acknowledgement.EventId, out var id) &&
            subscriptions.TryGetValue<ObservationSubscription>((identity.TenantId, identity.ConnectorId), out var subscription) &&
            subscription!.Pending.TryGetValue(id, out var completion))
        {
            var status = acknowledgement.Processed
                ? Mapping.IssuerComparison.Compare(completion.Document, acknowledgement.Attestation)
                : DocumentVerificationStatus.Unavailable;
            lock (completion)
            {
                if (!completion.Completion.Task.IsCompleted)
                {
                    logger?.LogInformation(
                        "document.issuer_comparison {EventId} {AttestationStatus} {GivenNamesTruncated} {Verification}",
                        id, acknowledgement.Attestation?.Status, completion.Document.GivenNamesTruncated, status);
                    outcomes.Set((identity.TenantId, identity.ConnectorId, id), status,
                        new MemoryCacheEntryOptions { Size = 1, AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(options.OutcomeMinutes) });
                    completion.Completion.TrySetResult(status);
                }
            }
            return FindOutcome(identity.TenantId, identity.ConnectorId, id);
        }
        return Guid.TryParse(acknowledgement.EventId, out var eventId)
            ? FindOutcome(identity.TenantId, identity.ConnectorId, eventId) : DocumentVerificationStatus.Unavailable;
    }

    public DocumentScanned? PendingDocument(ConnectorIdentity identity, string eventId) =>
        Guid.TryParse(eventId, out var id) && subscriptions.TryGetValue<ObservationSubscription>((identity.TenantId, identity.ConnectorId), out var subscription) &&
        subscription!.Pending.TryGetValue(id, out var pending) ? pending.Document : null;

    public DocumentVerificationStatus FindOutcome(Guid tenantId, Guid connectorId, Guid eventId) =>
        outcomes.TryGetValue<DocumentVerificationStatus>((tenantId, connectorId, eventId), out var status)
            ? status : DocumentVerificationStatus.Unavailable;

    public async Task<bool> DeliverAsync(Guid connectorId, DocumentScanned document, CancellationToken cancellationToken)
    {
        if (connectorId == Guid.Empty || !Guid.TryParse(document.TenantId, out var tenant) || tenant == Guid.Empty ||
            !Guid.TryParse(document.EventId, out var id) || id == Guid.Empty || document.CalculateSize() > 32768)
        {
            throw new ArgumentException("Invalid document observation.");
        }
        if (!await capacity.WaitAsync(0, cancellationToken))
        {
            return false;
        }
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(options.DeliveryTimeoutSeconds));
        try
        {
            await retry.ExecuteAsync(async token =>
            {
                if (!subscriptions.TryGetValue<ObservationSubscription>((tenant, connectorId), out var subscription))
                {
                    throw new IOException("CONNECTOR_OFFLINE");
                }
                await subscription!.Circuit.ExecuteAsync(async attemptToken =>
                {
                    var completion = new PendingObservation(document);
                    if (!subscription.Pending.TryAdd(id, completion))
                    {
                        throw new IOException("OBSERVATION_IN_PROGRESS");
                    }
                    try
                    {
                        if (!subscription.Events.Writer.TryWrite(document.Clone()))
                        {
                            throw new IOException("OBSERVER_CAPACITY");
                        }
                        if (await completion.Completion.Task.WaitAsync(TimeSpan.FromSeconds(options.AcknowledgementTimeoutSeconds), attemptToken) == DocumentVerificationStatus.Unspecified)
                        {
                            throw new IOException("OBSERVER_REJECTED");
                        }
                    }
                    catch (TimeoutException)
                    {
                        throw new IOException("OBSERVER_TIMEOUT");
                    }
                    finally
                    {
                        subscription.Pending.TryRemove(id, out _);
                    }
                }, token);
            }, deadline.Token);
            return true;
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested &&
            error is IOException or BrokenCircuitException or OperationCanceledException)
        {
            return false;
        }
        finally
        {
            capacity.Release();
        }
    }

    public void Dispose()
    {
        subscriptions.Dispose();
        outcomes.Dispose();
        capacity.Dispose();
    }
}
