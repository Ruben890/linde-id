using System.Net.Http.Json;
using Commons.Contracts.Connector.V1;
using LindeId.Connector.Configuration;
using LindeId.Connector.Errors;
using LindeId.Connector.Monitoring;
using LindeId.Connector.Processing;
using LindeId.Connector.Transport;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.CircuitBreaker;
using Polly.Timeout;
using Polly.Retry;

namespace LindeId.Connector.Hosting;

internal sealed class ConnectorWorker(IServiceProvider services, IHttpClientFactory clients, ConnectorOptions options, ConnectorMonitor monitor, IHostApplicationLifetime lifetime, ILogger<ConnectorWorker> logger, LindeId.Connector.Documents.Queues.DocumentObservationQueue observations) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        ValidationResult? pending = null;
        DocumentObservationAcknowledgement? pendingObservation = null;
        var observesDocuments = services.GetRequiredService<Microsoft.Extensions.Options.IOptions<DocumentObservationOptions>>().Value.Enabled;
        IProviderBinding[] bindings;
        try
        {
            bindings = services.GetServices<IProviderBinding>().ToArray();
            if ((bindings.Length == 0 && !observesDocuments || bindings.Length > 64) || bindings.Select(binding => binding.Capability.IssuingCountryAlpha3 + ":" + binding.Capability.DocumentType).Distinct().Count() != bindings.Length)
            {
                throw new ConnectorConfigurationException("Register unique provider capabilities.");
            }
        }
        catch (Exception)
        {
            Fatal();
            return;
        }

        var circuits = bindings.ToDictionary(binding => binding, _ => new ResiliencePipelineBuilder<ValidationResult>().AddCircuitBreaker(new CircuitBreakerStrategyOptions<ValidationResult> { FailureRatio = .5, MinimumThroughput = 4, SamplingDuration = TimeSpan.FromSeconds(30), BreakDuration = TimeSpan.FromSeconds(15), ShouldHandle = new PredicateBuilder<ValidationResult>().Handle<HttpRequestException>().Handle<TimeoutRejectedException>() }).AddTimeout(TimeSpan.FromSeconds(options.QueryTimeoutSeconds)).Build());
        var canonicalized = false;
        var fatal = false;
        var reconnect = new ResiliencePipelineBuilder<bool>()
            .AddRetry(new RetryStrategyOptions<bool>
            {
                ShouldHandle = new PredicateBuilder<bool>().HandleResult(true),
                MaxRetryAttempts = int.MaxValue,
                Delay = TimeSpan.FromSeconds(2),
                BackoffType = DelayBackoffType.Constant,
                UseJitter = true,
                MaxDelay = TimeSpan.FromSeconds(5)
            })
            .Build();
        try
        {
            await reconnect.ExecuteAsync(async token =>
            {
                try
                {
                    if (!canonicalized)
                    {
                        if (bindings.Length > 0)
                        {
                            await ResolveCountries(bindings, stoppingToken);
                        }
                        canonicalized = true;
                    }

                    await using IGatewayConnection connection = options.Transport == TransportKind.Grpc ? new GrpcGatewayConnection(options, stoppingToken) : new RestGatewayConnection(options, clients.CreateClient(ConnectorHttpClients.Exchange));
                    var hello = new ConnectorHello
                    {
                        ConnectorId = options.ConnectorId.ToString(),
                        ContractVersion = ContractVersion(observesDocuments),
                        ObserveDocuments = observesDocuments
                    };
                    hello.Capabilities.AddRange(bindings.Select(binding => binding.Capability));
                    var registration = await connection.ExchangeAsync(new()
                    {
                        Hello = hello
                    }, stoppingToken);
                    if (registration.RegistrationAccepted is null)
                    {
                        throw new ConnectorConfigurationException("Registration rejected.");
                    }

                    monitor.Set(ConnectorStatus.Ready);
                    while (!stoppingToken.IsCancellationRequested)
                    {
                        if (pendingObservation is not null || observations.Completed.Reader.TryRead(out pendingObservation))
                        {
                            var confirmation = await connection.ExchangeAsync(new()
                            {
                                DocumentObservationAcknowledgement = pendingObservation
                            }, stoppingToken);
                            if (confirmation.DocumentObservationAccepted?.EventId != pendingObservation.EventId)
                            {
                                throw new IOException("Observation result not accepted.");
                            }
                            if (confirmation.DocumentObservationAccepted.Status == DocumentVerificationStatus.Unspecified)
                            {
                                confirmation.DocumentObservationAccepted.Status = DocumentVerificationStatus.Unavailable;
                            }
                            await observations.Results.Writer.WriteAsync(confirmation.DocumentObservationAccepted, stoppingToken);
                            pendingObservation = null;
                        }
                        if (pending is not null)
                        {
                            var accepted = await connection.ExchangeAsync(new()
                            {
                                Result = pending
                            }, stoppingToken);
                            if (accepted.ResultAccepted?.JobId != pending.JobId || accepted.ResultAccepted.LeaseId != pending.LeaseId)
                            {
                                throw new IOException("Result not accepted.");
                            }

                            pending = null;
                        }

                        var response = await connection.ExchangeAsync(new()
                        {
                            Heartbeat = new()
                            {
                                ConnectorId = options.ConnectorId.ToString()
                            }
                        }, stoppingToken);
                        if (response.DocumentScanned is not null)
                        {
                            if (!observesDocuments || !observations.Incoming.Writer.TryWrite(response.DocumentScanned))
                            {
                                await connection.ExchangeAsync(new()
                                {
                                    DocumentObservationAcknowledgement = new()
                                    {
                                        EventId = response.DocumentScanned.EventId,
                                        Processed = false
                                    }
                                }, stoppingToken);
                            }
                            continue;
                        }

                        if (response.Job is null)
                        {
                            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                            continue;
                        }

                        var job = response.Job;
                        var binding = bindings.SingleOrDefault(binding => binding.Capability.IssuingCountryAlpha3 == job.IssuingCountryAlpha3 && binding.Capability.DocumentType == job.DocumentType);
                        if (binding is null)
                        {
                            throw new ConnectorConfigurationException("Unknown capability.");
                        }

                        var acknowledgement = await connection.ExchangeAsync(new()
                        {
                            Acknowledgement = new()
                            {
                                JobId = job.JobId,
                                LeaseId = job.LeaseId
                            }
                        }, stoppingToken);
                        if (acknowledgement.DeliveryAccepted?.LeaseId != job.LeaseId)
                        {
                            throw new IOException("Delivery not accepted.");
                        }

                        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                        var remaining = DateTimeOffset.FromUnixTimeMilliseconds(Math.Min(job.DeadlineUnixMs, job.LeaseExpiresUnixMs)) - DateTimeOffset.UtcNow;
                        if (remaining <= TimeSpan.Zero)
                        {
                            continue;
                        }

                        deadline.CancelAfter(remaining);
                        try
                        {
                            var query = circuits[binding].ExecuteAsync(token => new ValueTask<ValidationResult>(binding.QueryAsync(job, token)), deadline.Token).AsTask();
                            while (!query.IsCompleted)
                            {
                                if (await Task.WhenAny(query, Task.Delay(TimeSpan.FromSeconds(1), deadline.Token)) == query)
                                {
                                    break;
                                }

                                var progress = await connection.ExchangeAsync(new()
                                {
                                    Heartbeat = new()
                                    {
                                        ConnectorId = options.ConnectorId.ToString(),
                                        ActiveJobId = job.JobId,
                                        LeaseId = job.LeaseId
                                    }
                                }, deadline.Token);
                                if (progress.Cancellation is not null)
                                {
                                    await deadline.CancelAsync();
                                    break;
                                }
                            }

                            pending = await query;
                        }
                        catch (ConnectorConfigurationException)
                        {
                            throw;
                        }
                        catch (Exception) when (!stoppingToken.IsCancellationRequested)
                        {
                            pending = Unavailable(job);
                            monitor.Set(ConnectorStatus.Degraded, "PROVIDER_JOB_FAILED");
                        }

                        if (pending is null || pending.Status == ValidationStatus.Unspecified || !Enum.IsDefined(pending.Status) || pending.Checks.Count != job.RequestedChecks.Count || pending.Checks.Select(check => check.Capability).Distinct().Count() != pending.Checks.Count || pending.Checks.Any(check => !job.RequestedChecks.Contains(check.Capability) || check.Status == ValidationStatus.Unspecified || !Enum.IsDefined(check.Status)))
                        {
                            pending = Unavailable(job);
                        }

                        pending.JobId = job.JobId;
                        pending.LeaseId = job.LeaseId;
                        pending.TenantId = job.TenantId;
                        pending.VerificationId = job.VerificationId;
                        pending.CorrelationId = job.CorrelationId;
                        pending.AttemptNumber = job.AttemptNumber;
                        pending.SchemaVersion = "1.1";
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return false;
                }
                catch (Grpc.Core.RpcException error) when (error.StatusCode == Grpc.Core.StatusCode.InvalidArgument)
                {
                    fatal = true;
                    Fatal();
                    return false;
                }
                catch (Grpc.Core.RpcException error) when (error.StatusCode == Grpc.Core.StatusCode.FailedPrecondition)
                {
                    pending = null;
                    monitor.Set(ConnectorStatus.Degraded, "LEASE_REJECTED");
                }
                catch (LeaseRejectedException)
                {
                    pending = null;
                    monitor.Set(ConnectorStatus.Degraded, "LEASE_REJECTED");
                }
                catch (ConnectorConfigurationException)
                {
                    fatal = true;
                    Fatal();
                    return false;
                }
                catch (Exception)
                {
                    monitor.Set(ConnectorStatus.Degraded, "GATEWAY_UNAVAILABLE");
                    logger.LogWarning("Connector dependency unavailable; retry scheduled.");
                }

                return !stoppingToken.IsCancellationRequested;
            }, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutdown also cancels a scheduled Polly reconnect delay.
        }

        if (!fatal)
        {
            monitor.Set(ConnectorStatus.Stopped);
        }
    }

    private string ContractVersion(bool observesDocuments)
    {
        if (services.GetService<LindeId.Connector.Documents.Interfaces.IDocumentIssuerBinding>() is not null)
        {
            return "1.3";
        }
        return observesDocuments ? "1.2" : "1.1";
    }

    private async Task ResolveCountries(IProviderBinding[] bindings, CancellationToken ct)
    {
        using var client = clients.CreateClient(ConnectorHttpClients.Countries);
        using var response = await client.PostAsJsonAsync($"/{options.ApiVersion}/connector/countries", bindings.Select(binding => binding.Capability.IssuingCountryAlpha3).Distinct().ToArray(), ct);
        response.EnsureSuccessStatusCode();
        using var json = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        foreach (var binding in bindings)
        {
            var country = json.RootElement.GetProperty("countries").GetProperty(binding.Capability.IssuingCountryAlpha3).GetString();
            if (country is null)
            {
                throw new ConnectorConfigurationException("Invalid ISO country.");
            }

            binding.Capability.IssuingCountryAlpha3 = country;
        }
    }

    private static ValidationResult Unavailable(ValidationJob job)
    {
        var result = new ValidationResult
        {
            Status = ValidationStatus.Unavailable
        };
        result.Checks.AddRange(job.RequestedChecks.Select(check => new ValidationCheck { Capability = check, Status = ValidationStatus.Unavailable }));
        return result;
    }

    private void Fatal()
    {
        monitor.Set(ConnectorStatus.Fatal, "INVALID_CONNECTOR_CONFIGURATION");
        logger.LogCritical("Connector configuration invalid; stopping host.");
        lifetime.StopApplication();
    }
}
