using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Commons.Contracts.Http;
using Commons.Presentation.Mapping.Results;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Verification.Application.Services.Scanner;

namespace Auth.Presentation.Security.Scanner;

public sealed class ScannerAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger, UrlEncoder encoder, ScannerGrantService grants)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) || header.Length != 71)
        {
            return AuthenticateResult.NoResult();
        }
        var access = await grants.AuthenticateAsync(header[7..], Context.RequestAborted);
        if (access is null)
        {
            return AuthenticateResult.Fail("Scanner access unavailable.");
        }
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ApiProtocol.TenantClaim, access.TenantId.ToString()),
            new Claim(ApiProtocol.CredentialClaim, access.CredentialId.ToString()),
            new Claim(ApiProtocol.LifetimeClaim, "30"),
            new Claim(ScannerProtocol.SessionClaim, access.VerificationId.ToString()),
            new Claim(ScannerProtocol.ExpiryClaim, access.ExpiresAt.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture))
        }, ScannerProtocol.Scheme);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), ScannerProtocol.Scheme));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties) =>
        ResultHttpMapper.Problem(Context, 401, ApiErrorCode.UNAUTHENTICATED.ToString()).ExecuteAsync(Context);

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties) =>
        ResultHttpMapper.Problem(Context, 403, ApiErrorCode.SCOPE_REQUIRED.ToString()).ExecuteAsync(Context);
}
