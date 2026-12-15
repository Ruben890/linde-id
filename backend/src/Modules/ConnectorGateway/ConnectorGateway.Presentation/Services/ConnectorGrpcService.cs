using Commons.Contracts.Connector.V1;
using Grpc.Core;
using Microsoft.Extensions.DependencyInjection;

namespace ConnectorGateway.Presentation.Services;
public sealed class ConnectorGrpcService(IServiceScopeFactory scopes) : Commons.Contracts.Connector.V1.ConnectorGateway.ConnectorGatewayBase
{
    public override async Task Connect(IAsyncStreamReader<ConnectorClientMessage> requestStream, IServerStreamWriter<GatewayMessage> responseStream, ServerCallContext context)
    {
        var authorization = context.RequestHeaders.GetValue("authorization") ?? "";
        if (!authorization.StartsWith("Bearer ", StringComparison.Ordinal))
        {
            throw new RpcException(new Status(StatusCode.Unauthenticated, "CONNECTOR_UNAUTHORIZED"));
        }

        var registered = false;
        await foreach (var message in requestStream.ReadAllAsync(context.CancellationToken))
        {
            if (!registered && message.PayloadCase != ConnectorClientMessage.PayloadOneofCase.Hello)
            {
                throw new RpcException(new Status(StatusCode.FailedPrecondition, "REGISTRATION_REQUIRED"));
            }

            using var scope = scopes.CreateScope();
            var result = await scope.ServiceProvider.GetRequiredService<GatewayExchange>().ExchangeAsync(authorization[7..], message, context.CancellationToken);
            registered = true;
            await responseStream.WriteAsync(result, context.CancellationToken);
        }
    }
}
