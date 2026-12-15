using System.Net;
using Auth.Presentation.Filters;
using Auth.Presentation.Security;
using Commons.Application.DTOs.Results;
using Commons.Presentation.Filters.Exceptions;
using Commons.Presentation.Filters.Results;
using Commons.Presentation.Routing.Extensions;
using ConnectorGateway.Application.DTOs.Catalog;
using ConnectorGateway.Application.Interfaces;

namespace LindeId.Api.Endpoints.Administration;

public static class DocumentCatalogAdminEndpoints
{
    public static void MapDocumentCatalogAdministration(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapApiGroup("admin/document-tags")
            .RequireAuthorization(AdminProtocol.AdministratorPolicy)
            .AddEndpointFilter<ExceptionEndpointFilter>()
            .AddEndpointFilter<ResultEndpointFilter>()
            .AddEndpointFilter<CsrfFilter>();
        group.MapGet("", async (IAdminDocumentCatalog catalog, CancellationToken cancellationToken) =>
            Result<IReadOnlyList<AdminDocumentTag>>.Success(await catalog.ListAsync(cancellationToken)));
        group.MapGet("/policy/{tenantId:guid}", (Guid tenantId, IAppDocumentPolicyStore policies, CancellationToken ct) => policies.GetAsync(tenantId, ct));
        group.MapPost("/policy/{tenantId:guid}", (Guid tenantId, AppDocumentPolicySettings request, IAppDocumentPolicyStore policies, CancellationToken ct) => policies.SaveAsync(tenantId, request, ct));
        group.MapPost("/availability", async (DocumentTagAvailability request,
            IAdminDocumentCatalog catalog, CancellationToken cancellationToken) =>
            await catalog.SetEnabledAsync(request.Id, request.Enabled, cancellationToken)
                ? Result<bool>.Success(true)
                : Result<bool>.Failure(HttpStatusCode.NotFound, "DOCUMENT_TAG_NOT_FOUND"));
    }

    public sealed record DocumentTagAvailability(string Id, bool Enabled);
}
