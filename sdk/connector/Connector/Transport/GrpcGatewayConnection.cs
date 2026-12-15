using Commons.Contracts.Connector.V1;
using LindeId.Connector.Configuration;
using Grpc.Core;
using Grpc.Net.Client;

namespace LindeId.Connector.Transport;
internal sealed class GrpcGatewayConnection : IGatewayConnection
{
    private readonly GrpcChannel channel;
    private readonly AsyncDuplexStreamingCall<ConnectorClientMessage, GatewayMessage> stream;
    public GrpcGatewayConnection(ConnectorOptions options, CancellationToken ct)
    {
        channel = GrpcChannel.ForAddress(options.Gateway, new GrpcChannelOptions { MaxReceiveMessageSize = 65536, MaxSendMessageSize = 65536 });
        stream = new Commons.Contracts.Connector.V1.ConnectorGateway.ConnectorGatewayClient(channel).Connect(new Metadata { { "authorization", "Bearer " + options.Token } }, cancellationToken: ct);
    }

    public async Task<GatewayMessage> ExchangeAsync(ConnectorClientMessage message, CancellationToken ct)
    {
        await stream.RequestStream.WriteAsync(message, ct);
        if (!await stream.ResponseStream.MoveNext(ct))
        {
            throw new IOException("Gateway disconnected.");
        }

        return stream.ResponseStream.Current;
    }

    public ValueTask DisposeAsync()
    {
        stream.Dispose();
        channel.Dispose();
        return ValueTask.CompletedTask;
    }
}
