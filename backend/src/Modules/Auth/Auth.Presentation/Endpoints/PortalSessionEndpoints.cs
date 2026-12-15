using Auth.Application.Services;
using System.Net;
using System.Security.Claims;
using Auth.Application.Configuration;
using Auth.Application.DTOs.Authentication;
using Auth.Presentation.Security;
using Commons.Application.DTOs.Results;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Company.Application.Configuration;

namespace Auth.Presentation.Endpoints;

public static class PortalSessionEndpoints
{
    public static void MapPortalSession(this RouteGroupBuilder group, string scheme, string policy, bool company)
    {
        group.WithMetadata(new PortalSessionMetadata(scheme));
        group.MapGet("/csrf", (HttpContext context, IAntiforgery antiforgery) =>
            Result<string>.Success(antiforgery.GetAndStoreTokens(context).RequestToken!));
        group.MapPost("/login", (LoginRequest request, HttpContext context, AdministratorAuthentication service, AdminOptions options, CancellationToken ct) =>
            LoginAsync(request, context, service, options, scheme, company, ct)).RequireRateLimiting("AdminLogin");
        group.MapPost("/logout", async (HttpContext context) =>
        {
            await context.SignOutAsync(scheme);
            return Result<bool>.Success(true);
        });
        group.MapGet("/me", (HttpContext context, CredentialEnvironment environment, AdminOptions options) =>
            Result<object>.Success(new
            {
                username = context.User.Identity!.Name,
                role = context.User.FindFirstValue(ClaimTypes.Role),
                tenantId = context.User.FindFirstValue(AdminProtocol.Tenant),
                environment = environment.Value,
                apiBaseUrl = options.PublicApiBaseUrl
            }))
            .RequireAuthorization(policy);
    }

    private static async Task<Result<bool>> LoginAsync(LoginRequest request, HttpContext context, AdministratorAuthentication service, AdminOptions options, string scheme, bool company, CancellationToken ct)
    {
        var result = await service.LoginAsync(request, company, ct);
        if (!result.IsSuccess)
        {
            return Result<bool>.Failure((HttpStatusCode)result.StatusCode, result.Code!);
        }

        var user = result.Value!;
        if (user.TenantId.HasValue != company)
        {
            return Result<bool>.Failure(HttpStatusCode.Unauthorized, "ADMIN_LOGIN_FAILED");
        }
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(AdminProtocol.Stamp, user.SecurityStamp.ToString()),
            new(ClaimTypes.Role, Role(user))
        };
        if (user.TenantId.HasValue)
        {
            claims.Add(new(AdminProtocol.Tenant, user.TenantId.Value.ToString()));
        }

        await context.SignInAsync(scheme, new ClaimsPrincipal(new ClaimsIdentity(claims, scheme)), new AuthenticationProperties { IsPersistent = false, AllowRefresh = !company, ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(options.SessionMinutes) });
        return Result<bool>.Success(true);
    }

    private static string Role(AdministratorIdentity user)
    {
        if (user.IsManagedUser)
        {
            return AdminProtocol.MemberRole;
        }

        return user.TenantId.HasValue ? AdminProtocol.ReaderRole : AdminProtocol.AdministratorRole;
    }
}
