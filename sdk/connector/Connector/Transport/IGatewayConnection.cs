using Commons.Contracts.Connector.V1;

namespace LindeId.Connector.Transport;
internal interface IGatewayConnection : IAsyncDisposable
{
    Task<GatewayMessage> ExchangeAsync(ConnectorClientMessage message, CancellationToken ct);
}
