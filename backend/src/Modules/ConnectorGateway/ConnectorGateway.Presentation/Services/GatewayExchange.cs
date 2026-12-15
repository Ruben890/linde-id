using Commons.Contracts.Connector.V1;
using ConnectorGateway.Application.Interfaces;
using ConnectorGateway.Application.Configuration;
using Grpc.Core;

namespace ConnectorGateway.Presentation.Services;

public sealed class GatewayExchange(IConnectorStore store, IDocumentObservationQueries queries, ICountryCatalog catalog, GatewayOptions options, IDocumentObservationDelivery observations)
{
    public async Task<GatewayMessage> ExchangeAsync(string token, ConnectorClientMessage message, CancellationToken ct)
    {
        var identity = await store.AuthenticateAsync(token, ct) ?? throw new RpcException(new Status(StatusCode.Unauthenticated, "CONNECTOR_UNAUTHORIZED"));
        switch (message.PayloadCase)
        {
            case ConnectorClientMessage.PayloadOneofCase.Hello:
                var countries = message.Hello.Capabilities.Count == 0
                    ? new ConnectorGateway.Application.DTOs.CountryResolution(true, new Dictionary<string, string?>())
                    : await catalog.ResolveAsync(message.Hello.Capabilities.Select(capability => capability.IssuingCountryAlpha3).ToArray(), ct);
                if (message.Hello.Capabilities.Count > 0 && !countries.Available)
                {
                    throw new RpcException(new Status(StatusCode.Unavailable, "CATALOG_UNAVAILABLE"));
                }

                if (countries.Countries.Values.Any(code => code is null) || !await store.RegisterAsync(identity, message.Hello, ct))
                {
                    throw new RpcException(new Status(StatusCode.InvalidArgument, "INVALID_CONNECTOR_CONFIGURATION"));
                }

                if (message.Hello.ObserveDocuments && !observations.Subscribe(identity))
                {
                    throw new RpcException(new Status(StatusCode.ResourceExhausted, "OBSERVER_CAPACITY"));
                }

                return new()
                {
                    RegistrationAccepted = new()
                    {
                        ConnectorId = identity.ConnectorId.ToString(),
                        ContractVersion = message.Hello.ContractVersion
                    }
                };
            case ConnectorClientMessage.PayloadOneofCase.Heartbeat:
                if (message.Heartbeat.ConnectorId != identity.ConnectorId.ToString())
                {
                    throw new RpcException(new Status(StatusCode.PermissionDenied, "CONNECTOR_MISMATCH"));
                }

                // A REST connection survives a Gateway restart; restore only its registered capability.
                if (await store.IsDocumentObserverAsync(identity, ct) && !observations.Subscribe(identity))
                {
                    throw new RpcException(new Status(StatusCode.ResourceExhausted, "OBSERVER_CAPACITY"));
                }

                if (message.Heartbeat.ActiveJobId.Length > 0)
                {
                    if (!Guid.TryParse(message.Heartbeat.ActiveJobId, out var activeJob) || !Guid.TryParse(message.Heartbeat.LeaseId, out var lease))
                    {
                        throw new RpcException(new Status(StatusCode.InvalidArgument, "INVALID_LEASE"));
                    }

                    if (!await store.IsLeaseActiveAsync(identity, activeJob, lease, ct))
                    {
                        return new()
                        {
                            Cancellation = new()
                            {
                                JobId = activeJob.ToString(),
                                LeaseId = lease.ToString(),
                                ReasonCode = "LEASE_CANCELLED"
                            }
                        };
                    }

                    return new()
                    {
                        Idle = new()
                    };
                }

                var until = DateTimeOffset.UtcNow.AddSeconds(options.PollSeconds);
                do
                {
                    var observation = observations.Take(identity);
                    if (observation is not null)
                    {
                        if (observation.TenantId == identity.TenantId.ToString() &&
                            await queries.IsObservationCurrentAsync(observation, ct))
                        {
                            return new()
                            {
                                DocumentScanned = observation
                            };
                        }
                        observations.Acknowledge(identity, new()
                        {
                            EventId = observation.EventId,
                            Processed = false
                        });
                    }
                    if (observations.IsAwaitingAcknowledgement(identity))
                    {
                        return new()
                        {
                            Idle = new()
                        };
                    }
                    var job = await store.LeaseAsync(identity, ct);
                    if (job is not null)
                    {
                        return new()
                        {
                            Job = job
                        };
                    }

                    await Task.Delay(500, ct);
                    identity = await store.AuthenticateAsync(token, ct) ?? throw new RpcException(new Status(StatusCode.Unauthenticated, "CONNECTOR_UNAUTHORIZED"));
                }
                while (DateTimeOffset.UtcNow < until);
                return new()
                {
                    Idle = new()
                };
            case ConnectorClientMessage.PayloadOneofCase.DocumentObservationAcknowledgement:
                var pendingObservation = observations.PendingDocument(identity, message.DocumentObservationAcknowledgement.EventId);
                if (pendingObservation is not null && !await queries.IsObservationCurrentAsync(pendingObservation, ct))
                {
                    observations.Acknowledge(identity, new()
                    {
                        EventId = pendingObservation.EventId,
                        Processed = false
                    });
                    return new()
                    {
                        DocumentObservationAccepted = new()
                        {
                            EventId = pendingObservation.EventId,
                            Status = DocumentVerificationStatus.Cancelled
                        }
                    };
                }
                var observationResult = observations.Acknowledge(identity, message.DocumentObservationAcknowledgement);
                return new()
                {
                    DocumentObservationAccepted = new()
                    {
                        EventId = message.DocumentObservationAcknowledgement.EventId,
                        Status = observationResult
                    }
                };
            case ConnectorClientMessage.PayloadOneofCase.Acknowledgement:
                if (!await store.AcknowledgeAsync(identity, message.Acknowledgement, ct))
                {
                    throw new RpcException(new Status(StatusCode.FailedPrecondition, "LEASE_UNAVAILABLE"));
                }

                return new()
                {
                    DeliveryAccepted = new()
                    {
                        JobId = message.Acknowledgement.JobId,
                        LeaseId = message.Acknowledgement.LeaseId
                    }
                };
            case ConnectorClientMessage.PayloadOneofCase.Result:
                if (!await store.CompleteAsync(identity, message.Result, ct))
                {
                    throw new RpcException(new Status(StatusCode.FailedPrecondition, "RESULT_REJECTED"));
                }

                return new()
                {
                    ResultAccepted = new()
                    {
                        JobId = message.Result.JobId,
                        LeaseId = message.Result.LeaseId
                    }
                };
            default:
                throw new RpcException(new Status(StatusCode.InvalidArgument, "INVALID_MESSAGE"));
        }
    }
}
