using Administration.Application.DTOs.Workspace;
using Administration.Application.Enums;
using Administration.Application.Interfaces.Workspace;
using Auth.Application.Configuration;
using Auth.Presentation.Filters;
using Auth.Presentation.Security;
using Commons.Application.DTOs.Results;
using Commons.Contracts.Http;
using Commons.Presentation.Filters.Exceptions;
using Commons.Presentation.Filters.Results;
using Commons.Presentation.Routing.Extensions;
using System.Security.Claims;

namespace LindeId.Api.Endpoints.Administration;

public static class WorkspaceAdministrationEndpoints
{
    public static void MapWorkspaceAdministration(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapApiGroup("admin/workspace")
            .RequireAuthorization(AdminProtocol.Scheme)
            .AddEndpointFilter<ExceptionEndpointFilter>()
            .AddEndpointFilter<ResultEndpointFilter>()
            .AddEndpointFilter<CsrfFilter>()
            .AddEndpointFilter(async (invocation, next) =>
            {
                invocation.HttpContext.Response.Headers.CacheControl = "no-store";
                return await next(invocation);
            });
        group.MapGet("", (HttpContext context, AdminOptions options, IWorkspaceAccess service, CancellationToken ct) =>
            service.ListAsync(Actor(context), IsAdmin(context), options.CompanyName, ct));
        group.MapGet("/installation", (AdminOptions options) =>
            Result<InstallationProfile>.Success(new(options.CompanyName, options.CompanyAddress, options.CompanyWebsite)))
            .RequireAuthorization(AdminProtocol.AdministratorPolicy);
        group.MapGet("/environments/{id:guid}/permissions", async (HttpContext context, Guid id, IWorkspaceAccess service, CancellationToken ct) =>
            Result<int>.Success((int)await service.PermissionsAsync(Actor(context), IsAdmin(context), id, ct)));
        group.MapGet("/environments/{id:guid}/variables", (HttpContext context, Guid id, IWorkspaceVariables service, CancellationToken ct) =>
            service.ListAsync(Actor(context), IsAdmin(context), id, ct));
        group.MapPost("/environments/{id:guid}/variables", (HttpContext context, Guid id, WorkspaceVariableRequest request, IWorkspaceVariables service, CancellationToken ct) =>
            service.WriteAsync(Actor(context), IsAdmin(context), id, request, ct));
        group.MapPost("/environments/{id:guid}/variables/view", (HttpContext context, Guid id, WorkspaceVariableReveal request, IWorkspaceVariables service, CancellationToken ct) =>
            service.RevealAsync(Actor(context), IsAdmin(context), id, request.Name, WorkspacePermission.ViewVariableValue, Correlation(context), ct));
        group.MapPost("/environments/{id:guid}/variables/copy", (HttpContext context, Guid id, WorkspaceVariableReveal request, IWorkspaceVariables service, CancellationToken ct) =>
            service.RevealAsync(Actor(context), IsAdmin(context), id, request.Name, WorkspacePermission.CopyVariableValue, Correlation(context), ct));

        var management = group.MapGroup("/management").RequireAuthorization(AdminProtocol.AdministratorPolicy);
        management.MapGet("", (IWorkspaceMembershipCatalog service, CancellationToken ct) => service.CatalogAsync(ct));
        management.MapPost("/roles", (WorkspaceRoleRequest request, IWorkspaceRoleCommands service, CancellationToken ct) => service.CreateRoleAsync(request, ct));
        management.MapPost("/users", (WorkspaceUserRequest request, IWorkspaceUserCommands service, CancellationToken ct) => service.CreateUserAsync(request, ct));
        management.MapPost("/grants", (WorkspaceGrantRequest request, IWorkspaceGrantCommands service, CancellationToken ct) => service.GrantAsync(request, ct));
        management.MapPost("/grants/{userId:guid}/{environmentId:guid}/revoke", (Guid userId, Guid environmentId, IWorkspaceGrantCommands service, CancellationToken ct) =>
            service.RevokeAsync(userId, environmentId, ct));
        management.MapPost("/apps/{appId:guid}/environments", (Guid appId, WorkspaceEnvironmentRequest request, IWorkspaceEnvironmentCommands service, CancellationToken ct) =>
            service.CreateEnvironmentAsync(appId, request.Environment, ct));
    }

    private static Guid Actor(HttpContext context) => Guid.Parse(context.User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static bool IsAdmin(HttpContext context) => context.User.IsInRole(AdminProtocol.AdministratorRole);

    private static Guid Correlation(HttpContext context) => (Guid)context.Items[ApiProtocol.CorrelationItem]!;
}
