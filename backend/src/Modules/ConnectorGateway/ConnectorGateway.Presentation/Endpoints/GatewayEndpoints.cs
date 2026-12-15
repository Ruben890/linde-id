using Commons.Contracts.Connector.V1;
using Commons.Presentation.Routing.Extensions;
using ConnectorGateway.Application.Interfaces;
using ConnectorGateway.Presentation.Services;
using Google.Protobuf;
using Grpc.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ConnectorGateway.Presentation.Endpoints;
public static class GatewayEndpoints
{
    public static void MapConnectorGateway(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGrpcService<ConnectorGrpcService>();
        var group = endpoints.MapApiGroup("connector");
        group.MapPost("/exchange", async (HttpContext context, GatewayExchange exchange, CancellationToken ct) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var authorization = context.Request.Headers.Authorization.ToString();
            if (!authorization.StartsWith("Bearer ", StringComparison.Ordinal))
            {
                return Results.Problem(statusCode: 401, title: "CONNECTOR_UNAUTHORIZED");
            }

            try
            {
                context.Request.EnableBuffering(65536, 65536);
                using var reader = new StreamReader(context.Request.Body);
                var message = JsonParser.Default.Parse<ConnectorClientMessage>(await reader.ReadToEndAsync(ct));
                var result = await exchange.ExchangeAsync(authorization[7..], message, ct);
                return Results.Text(JsonFormatter.Default.Format(result), "application/json");
            }
            catch (RpcException error)
            {
                return Results.Problem(statusCode: error.StatusCode == StatusCode.Unauthenticated ? 401 : error.StatusCode == StatusCode.Unavailable ? 503 : error.StatusCode == StatusCode.FailedPrecondition ? 409 : 400, title: error.Status.Detail);
            }
            catch (InvalidProtocolBufferException)
            {
                return Results.Problem(statusCode: 400, title: "INVALID_MESSAGE");
            }
            catch (IOException)
            {
                return Results.Problem(statusCode: 413, title: "MESSAGE_TOO_LARGE");
            }
        });
        group.MapPost("/countries", async (string[] countries, HttpContext context, IConnectorStore store, ICountryCatalog catalog, CancellationToken ct) =>
        {
            var authorization = context.Request.Headers.Authorization.ToString();
            if (!authorization.StartsWith("Bearer ", StringComparison.Ordinal) || await store.AuthenticateAsync(authorization[7..], ct)is null)
            {
                return Results.Problem(statusCode: 401, title: "CONNECTOR_UNAUTHORIZED");
            }

            if (countries.Length is < 1 or > 128 || countries.Any(country => country is null || country.Length is < 2 or > 3 || !country.All(char.IsAsciiLetter)))
            {
                return Results.Problem(statusCode: 400, title: "INVALID_COUNTRIES");
            }

            var result = await catalog.ResolveAsync(countries, ct);
            return result.Available ? Results.Json(result) : Results.Problem(statusCode: 503, title: "CATALOG_UNAVAILABLE");
        });
    }
}
