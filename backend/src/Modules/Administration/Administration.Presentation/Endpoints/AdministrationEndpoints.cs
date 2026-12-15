using Company.Domain.Enums;
using Auth.Presentation.Endpoints;
using Auth.Application.Services;
using Auth.Application.Interfaces.Services;
using System.Net;
using System.Security.Claims;
using Auth.Application.DTOs.Authentication;
using Administration.Application.DTOs.Commands;
using Administration.Application.Interfaces.Repositories;
using Administration.Application.Services;
using Auth.Presentation.Filters;
using Auth.Presentation.Security;
using Commons.Application.DTOs.Results;
using Commons.Contracts.Http;
using Commons.Presentation.Filters.Exceptions;
using Commons.Presentation.Filters.Results;
using Commons.Presentation.Routing.Extensions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Administration.Presentation.Endpoints;

public static class AdministrationEndpoints
{
    public static void MapAdministration(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapApiGroup("admin").AddEndpointFilter<ExceptionEndpointFilter>().AddEndpointFilter<ResultEndpointFilter>().AddEndpointFilter<CsrfFilter>();
        group.MapPortalSession(AdminProtocol.Scheme, AdminProtocol.Scheme, company: false);
        group.MapPost("/recovery", (RecoveryRequest request, HttpContext context, IAdministratorRecovery service, CancellationToken ct) => service.ResetAsync(request, context.Request.Headers["X-Operations-Key"].ToString(), Correlation(context), ct)).RequireRateLimiting("AdminRecovery");
        group.MapPost("/password", async (PasswordChangeRequest request, HttpContext context, AdministratorAuthentication service, CancellationToken ct) =>
        {
            var result = await service.ChangePasswordAsync(Actor(context), request, ct);
            if (result.IsSuccess)
            {
                await context.SignOutAsync(AdminProtocol.Scheme);
            }

            return result;
        }).RequireAuthorization(AdminProtocol.Scheme).RequireRateLimiting("AdminLogin");
        group.MapGet("/tenants", async (string? search, bool? enabled, int? page, DeploymentEnvironment? environment, IAdminData data, CancellationToken ct) =>
        {
            if (search?.Length > 150 || page is < 1 or > 100000 ||
                environment.HasValue && !Enum.IsDefined(environment.Value))
            {
                return Result<object>.Failure(HttpStatusCode.BadRequest, "INVALID_REQUEST");
            }

            return Result<object>.Success(await data.ListAsync(search, enabled, page ?? 1, ct, environment));
        }).RequireAuthorization(AdminProtocol.AdministratorPolicy);
        group.MapGet("/tenants/{id:guid}", async (Guid id, IAdminData data, CancellationToken ct) =>
        {
            var value = await data.FindCompanyAsync(id, ct);
            return value is null ? Result<object>.Failure(HttpStatusCode.NotFound, "TENANT_NOT_FOUND") : Result<object>.Success(value);
        }).RequireAuthorization(AdminProtocol.AdministratorPolicy);
        group.MapGet("/tenants/{id:guid}/credentials", async (Guid id, IAdminData data, CancellationToken ct) => Result<object>.Success(await data.CredentialsAsync(id, ct))).RequireAuthorization(AdminProtocol.AdministratorPolicy);
        group.MapGet("/tenants/{id:guid}/readers", async (Guid id, IAdminData data, CancellationToken ct) => Result<object>.Success(await data.ReadersAsync(id, ct))).RequireAuthorization(AdminProtocol.AdministratorPolicy);
        group.MapPost("/operations", (AdminCommand request, HttpContext context, TenantManagement service, CancellationToken ct) => service.ExecuteAsync(request, Actor(context), context.Request.Headers[ApiProtocol.IdempotencyHeader].ToString(), Correlation(context), ct)).RequireAuthorization(AdminProtocol.AdministratorPolicy);
        group.MapPost("/tenants/{id:guid}/credentials/{credential:guid}/copy", (Guid id, Guid credential, HttpContext context, IAdminData data, CancellationToken ct) => data.CopyAsync(id, credential, Actor(context), Correlation(context), ct)).RequireAuthorization(AdminProtocol.AdministratorPolicy);
    }

    private static Guid Actor(HttpContext context) => Guid.Parse(context.User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private static Guid Tenant(HttpContext context) => Guid.Parse(context.User.FindFirstValue(AdminProtocol.Tenant)!);
    private static Guid Correlation(HttpContext context) => (Guid)context.Items[ApiProtocol.CorrelationItem]!;
}
