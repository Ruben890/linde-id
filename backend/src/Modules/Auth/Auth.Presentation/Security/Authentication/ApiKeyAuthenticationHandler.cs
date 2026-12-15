using Commons.Contracts.Http;
using Commons.Presentation.Mapping.Results;
using Auth.Application.Interfaces.Authentication;
using Company.Domain.Enums;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Auth.Presentation.Security.Authentication;

public sealed class ApiKeyAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger, UrlEncoder encoder, IApiKeyAuthenticator authenticator)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    private static readonly IReadOnlyDictionary<ApiScope, string> ScopeNames = new Dictionary<ApiScope, string>
    {
        [ApiScope.VerificationCreate] = ApiProtocol.CreateScope,
        [ApiScope.VerificationRead] = ApiProtocol.ReadScope,
        [ApiScope.VerificationResume] = ApiProtocol.ResumeScope,
        [ApiScope.VerificationCancel] = ApiProtocol.CancelScope
    };

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var authorization = Request.Headers.Authorization.ToString();
        var prefix = ApiProtocol.Scheme + " ";
        if (!authorization.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || authorization.Length > 128)
        {
            return AuthenticateResult.NoResult();
        }

        var tenant = await authenticator.AuthenticateAsync(authorization[prefix.Length..], Context.RequestAborted);
        if (tenant is null)
        {
            return AuthenticateResult.Fail("Invalid API credential.");
        }

        List<Claim> claims =
        [
            new(ApiProtocol.TenantClaim, tenant.TenantId.ToString()),
            new(ApiProtocol.CredentialClaim, tenant.CredentialId.ToString()),
            new(ApiProtocol.LifetimeClaim, tenant.LifetimeMinutes.ToString(CultureInfo.InvariantCulture))
        ];
        foreach (var scope in ScopeNames)
        {
            if (tenant.Scopes.HasFlag(scope.Key))
            {
                claims.Add(new Claim(ApiProtocol.ScopeClaim, scope.Value));
            }
        }

        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity(claims, ApiProtocol.Scheme)), ApiProtocol.Scheme));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.Headers.WWWAuthenticate = ApiProtocol.Scheme;
        return ResultHttpMapper.Problem(Context, 401, ApiErrorCode.UNAUTHENTICATED.ToString()).ExecuteAsync(Context);
    }

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties) =>
        ResultHttpMapper.Problem(Context, 403, ApiErrorCode.SCOPE_REQUIRED.ToString()).ExecuteAsync(Context);
}
