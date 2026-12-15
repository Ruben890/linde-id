using System.Security.Claims;
using Auth.Presentation.Filters;
using Auth.Presentation.Security;
using Commons.Application.DTOs.Results;
using Commons.Contracts.Http;
using Commons.Presentation.Filters.Exceptions;
using Commons.Presentation.Filters.Results;
using Commons.Presentation.Routing.Extensions;
using ConnectorGateway.Application.DTOs;
using ConnectorGateway.Application.Interfaces;

namespace LindeId.Api.Endpoints.Administration;

public static class ConnectorAdminEndpoints
{
    public static void MapConnectorAdministration(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapApiGroup("admin/connectors").RequireAuthorization(AdminProtocol.AdministratorPolicy).AddEndpointFilter<ExceptionEndpointFilter>().AddEndpointFilter<ResultEndpointFilter>().AddEndpointFilter<CsrfFilter>();
        group.MapGet("/{tenant:guid}", async (Guid tenant, IConnectorAdministration service, CancellationToken ct) => Result<IReadOnlyList<ConnectorKeySummary>>.Success(await service.ListAsync(tenant, ct)));
        group.MapPost("/issue", (ConnectorKeyCommand command, HttpContext context, IConnectorAdministration service, CancellationToken ct) =>
        {
            Guid.TryParse(context.Request.Headers[ApiProtocol.IdempotencyHeader], out var operation);
            return service.IssueAsync(command, Actor(context), Correlation(context), operation, ct);
        });
        group.MapPost("/{tenant:guid}/{credential:guid}/revoke", (Guid tenant, Guid credential, HttpContext context, IConnectorAdministration service, CancellationToken ct) => service.RevokeAsync(tenant, credential, Actor(context), Correlation(context), ct));
        group.MapPost("/{tenant:guid}/{credential:guid}/copy", (Guid tenant, Guid credential, HttpContext context, IConnectorAdministration service, CancellationToken ct) => service.CopyAsync(tenant, credential, Actor(context), Correlation(context), ct));
    }

    private static Guid Actor(HttpContext context) => Guid.Parse(context.User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private static Guid Correlation(HttpContext context) => (Guid)context.Items[ApiProtocol.CorrelationItem]!;
}
