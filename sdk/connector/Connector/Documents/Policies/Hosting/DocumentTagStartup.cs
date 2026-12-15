using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LindeId.Connector.Configuration;
using LindeId.Connector.Documents.Policies.DTOs;
using LindeId.Connector.Documents.Policies.Services;
using LindeId.Connector.Errors;
using LindeId.Connector.Monitoring;
using LindeId.Connector.Transport;
using Microsoft.Extensions.Hosting;
using Polly;
using Polly.Retry;

namespace LindeId.Connector.Documents.Policies.Hosting;

internal sealed class DocumentTagStartup(
    IHttpClientFactory clients,
    ConnectorOptions options,
    DocumentTagSelection selection,
    ConnectorMonitor monitor) : IHostedLifecycleService
{
    public async Task StartingAsync(CancellationToken cancellationToken)
    {
        var retry = new ResiliencePipelineBuilder<bool>().AddRetry(new RetryStrategyOptions<bool>
        {
            ShouldHandle = new PredicateBuilder<bool>().HandleResult(false),
            MaxRetryAttempts = int.MaxValue,
            Delay = TimeSpan.FromSeconds(options.DocumentTagsRetrySeconds),
            BackoffType = DelayBackoffType.Constant,
            UseJitter = true
        }).Build();
        try
        {
            await retry.ExecuteAsync(ResolveAsync, cancellationToken);
        }
        catch (ConnectorConfigurationException)
        {
            monitor.Set(ConnectorStatus.Fatal, "INVALID_DOCUMENT_TAG_CONFIGURATION");
            throw;
        }
    }

    private async ValueTask<bool> ResolveAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var client = clients.CreateClient(ConnectorHttpClients.DocumentTags);
            using var response = await client.PostAsJsonAsync(
                $"/{options.ApiVersion}/connector/document-tags/resolve", selection.Ids, cancellationToken);
            if (response.StatusCode == HttpStatusCode.TooManyRequests || (int)response.StatusCode >= 500)
            {
                return Degraded();
            }
            if (response.StatusCode != HttpStatusCode.OK)
            {
                throw new ConnectorConfigurationException("Document tags could not be validated. Check the catalog, connector credential and API version.");
            }
            var result = await response.Content.ReadFromJsonAsync<DocumentTagCatalogResponse>(cancellationToken);
            if (result?.Value is null)
            {
                throw new ConnectorConfigurationException("Invalid document tag catalog response.");
            }
            selection.Initialize(result.Value);
            return true;
        }
        catch (JsonException)
        {
            throw new ConnectorConfigurationException("Invalid document tag catalog response.");
        }
        catch (HttpRequestException)
        {
            return Degraded();
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Degraded();
        }
    }

    private bool Degraded()
    {
        monitor.Set(ConnectorStatus.Degraded, "DOCUMENT_TAG_CATALOG_UNAVAILABLE");
        return false;
    }

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
