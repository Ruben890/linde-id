using LindeId.Connector.Errors;
using System.Net;
using System.Text;
using Commons.Contracts.Connector.V1;
using LindeId.Connector.Configuration;
using Google.Protobuf;

namespace LindeId.Connector.Transport;

internal sealed class RestGatewayConnection : IGatewayConnection
{
    private readonly HttpClient http;
    private readonly string path;
    public RestGatewayConnection(ConnectorOptions options, HttpClient client)
    {
        http = client;
        path = $"/{options.ApiVersion}/connector/exchange";
    }

    public async Task<GatewayMessage> ExchangeAsync(ConnectorClientMessage message, CancellationToken ct)
    {
        using var content = new StringContent(JsonFormatter.Default.Format(message), Encoding.UTF8, "application/json");
        using var response = await http.PostAsync(path, content, ct);
        if (response.StatusCode == HttpStatusCode.Conflict)
        {
            throw new LeaseRejectedException();
        }

        if (response.StatusCode == HttpStatusCode.BadRequest && message.Hello is not null)
        {
            throw new ConnectorConfigurationException("Registration rejected.");
        }

        response.EnsureSuccessStatusCode();
        return JsonParser.Default.Parse<GatewayMessage>(await response.Content.ReadAsStringAsync(ct));
    }

    public ValueTask DisposeAsync()
    {
        http.Dispose();
        return ValueTask.CompletedTask;
    }
}
