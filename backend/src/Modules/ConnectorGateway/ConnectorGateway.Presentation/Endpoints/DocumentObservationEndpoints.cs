using ConnectorGateway.Application.Configuration;
using Commons.Contracts.Connector.V1;
using Commons.Presentation.Filters.Exceptions;
using Commons.Presentation.Filters.Results;
using Commons.Presentation.Routing.Extensions;
using ConnectorGateway.Application.Interfaces;
using Google.Protobuf;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ConnectorGateway.Presentation.Endpoints;

public static class DocumentObservationEndpoints
{
    public const string WorkerHeader = "X-Document-Worker-Key";

    public static void MapDocumentObservations(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapApiGroup("internal/document-observations")
            .AddEndpointFilter<ExceptionEndpointFilter>()
            .AddEndpointFilter<ResultEndpointFilter>()
            .RequireRateLimiting("document-workers");
        group.MapPost("", SubmitAsync);
        group.MapGet("/{tenantId:guid}/{eventId:guid}", (Guid tenantId, Guid eventId, HttpContext context, IObservationIngress ingress) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return ingress.IsAuthorized(context.Request.Headers[WorkerHeader].ToString())
                ? ingress.Find(tenantId, eventId) : ingress.Unauthorized();
        });
    }

    private static async Task<object> SubmitAsync(HttpContext context, IObservationIngress ingress, DocumentDispatchOptions options, CancellationToken cancellationToken)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (!ingress.IsAuthorized(context.Request.Headers[WorkerHeader].ToString()))
        {
            return ingress.Unauthorized();
        }
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(options.IngressTimeoutSeconds));
        using var reader = new StreamReader(context.Request.Body);
        var buffer = new char[32769];
        var length = await reader.ReadBlockAsync(buffer.AsMemory(), deadline.Token);
        if (length > 32768)
        {
            return ingress.InvalidRequest();
        }
        try
        {
            var message = JsonParser.Default.Parse<DocumentScanned>(new string(buffer, 0, length));
            return await ingress.SubmitAsync(message, cancellationToken);
        }
        catch (InvalidProtocolBufferException)
        {
            return ingress.InvalidRequest();
        }
    }
}
