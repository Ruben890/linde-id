using System.Text.Json;
using Commons.Presentation.Filters.Exceptions;
using Commons.Presentation.Filters.Results;
using Commons.Presentation.Routing.Extensions;
using ConnectorGateway.Application.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Routing;

namespace ConnectorGateway.Presentation.Endpoints;

public static class DocumentTagEndpoints
{
    public static void MapDocumentTagCatalog(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapApiGroup("connector/document-tags")
            .AddEndpointFilter<ExceptionEndpointFilter>()
            .AddEndpointFilter<ResultEndpointFilter>()
            .MapPost("/resolve", async (HttpContext context, DocumentTagCatalogService service,
                CancellationToken cancellationToken) =>
            {
                context.Response.Headers.CacheControl = "no-store";
                var limit = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
                if (limit is { IsReadOnly: false })
                {
                    limit.MaxRequestBodySize = 16384;
                }
                if (!context.Request.HasJsonContentType())
                {
                    throw new BadHttpRequestException("JSON document tag list required.");
                }
                try
                {
                    var tags = await context.Request.ReadFromJsonAsync<string[]>(cancellationToken)
                        ?? throw new BadHttpRequestException("Document tag list required.");
                    return await service.ResolveAsync(context.Request.Headers.Authorization.ToString(), tags, cancellationToken);
                }
                catch (JsonException)
                {
                    throw new BadHttpRequestException("Invalid document tag list.");
                }
            });
    }
}
