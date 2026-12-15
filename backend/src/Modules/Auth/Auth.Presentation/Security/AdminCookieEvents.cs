using Auth.Application.Interfaces.Repositories;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Commons.Presentation.Mapping.Results;

namespace Auth.Presentation.Security;

public sealed class AdminCookieEvents(IAdministratorRepository repository) : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        if (!Guid.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
        {
            context.RejectPrincipal();
            return;
        }

        var user = await repository.FindAsync(id, context.HttpContext.RequestAborted);
        if (user is null || context.Principal?.FindFirstValue(AdminProtocol.Stamp) != user.SecurityStamp.ToString() || (user.TenantId.HasValue && !await repository.IsTenantEnabledAsync(user.TenantId.Value, context.HttpContext.RequestAborted)))
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(context.Scheme.Name);
        }
    }

    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context) => ResultHttpMapper.Problem(context.HttpContext, 401, "ADMIN_AUTH_REQUIRED").ExecuteAsync(context.HttpContext);
    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context) => ResultHttpMapper.Problem(context.HttpContext, 403, "ADMIN_FORBIDDEN").ExecuteAsync(context.HttpContext);
}
