using Documents.Infrastructure.Transport.DTOs;
using System.Net.Http.Json;
using System.Text;
using Commons.Application.DTOs.Results;
using Commons.Contracts.Connector.V1;
using Commons.Contracts.Http;
using Commons.Infrastructure.Messaging.Serialization;
using Documents.Infrastructure.Configuration.Options;
using Documents.Infrastructure.Transport.Interfaces;
using Google.Protobuf;

namespace Documents.Infrastructure.Transport;

// Optional adapter for a future external host. It is not registered by the integrated API.
public sealed class HttpObservationTransport : IObservationTransport
{
    private readonly HttpClient client;
    private readonly DocumentProcessingOptions options;

    public HttpObservationTransport(HttpClient client, DocumentProcessingOptions options)
    {
        if (options.GatewayRequestTimeoutSeconds is < 1 or > 60 ||
            options.WorkerKey.Length is < 32 or > 256 || !Uri.TryCreate(options.GatewayUrl, UriKind.Absolute, out var gateway) ||
            gateway.UserInfo.Length > 0 || gateway.Query.Length > 0 || gateway.Fragment.Length > 0 ||
            (gateway.Scheme != Uri.UriSchemeHttps && !(options.AllowLoopbackHttp && gateway.IsLoopback && gateway.Scheme == Uri.UriSchemeHttp)))
        {
            throw new InvalidOperationException("Invalid remote observation transport configuration.");
        }
        this.client = client;
        this.options = options;
        this.client.Timeout = TimeSpan.FromSeconds(options.GatewayRequestTimeoutSeconds);
    }

    public async Task<Result<DocumentObservationReceipt>?> SubmitAsync(DocumentScanned document, CancellationToken cancellationToken)
    {
        using var request = Request(HttpMethod.Post, options.GatewayUrl);
        request.Content = new StringContent(JsonFormatter.Default.Format(document), Encoding.UTF8, "application/json");
        return await SendAsync(request, cancellationToken);
    }

    public async Task<Result<DocumentObservationReceipt>?> FindAsync(Guid companyId, Guid eventId, CancellationToken cancellationToken)
    {
        using var request = Request(HttpMethod.Get, $"{options.GatewayUrl.TrimEnd('/')}/{companyId:D}/{eventId:D}");
        return await SendAsync(request, cancellationToken);
    }

    private HttpRequestMessage Request(HttpMethod method, string uri)
    {
        var request = new HttpRequestMessage(method, uri);
        request.Headers.Add("X-Document-Worker-Key", options.WorkerKey);
        return request;
    }

    private async Task<Result<DocumentObservationReceipt>?> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
        if (!response.IsSuccessStatusCode)
        {
            // Do not propagate server bodies, private values or provider exception text.
            return (int)response.StatusCode >= 400
                ? Result<DocumentObservationReceipt>.Failure(response.StatusCode, ApiErrorCode.HTTP_ERROR.ToString()) : null;
        }
        await response.Content.LoadIntoBufferAsync(4096, token);
        return await response.Content.ReadFromJsonAsync<Result<DocumentObservationReceipt>>(EventJson.Options, token);
    }
}
