using Microsoft.AspNetCore.Builder;
using Auth.Presentation.Security.Authentication;
using Commons.Contracts.Http;
using Commons.Presentation.Mapping.Results;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;

namespace Auth.Presentation.Security.Configuration;

public static class SecurityRegistration
{
    public static void AddSessionSecurity(this IServiceCollection services)
    {
        services.AddAuthentication(ApiProtocol.Scheme)
            .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(ApiProtocol.Scheme, _ => { });
        services.AddAuthorization(options =>
        {
            foreach (var scope in new[] { ApiProtocol.CreateScope, ApiProtocol.ReadScope, ApiProtocol.ResumeScope, ApiProtocol.CancelScope })
            {
                options.AddPolicy(scope, policy => policy.RequireAuthenticatedUser().RequireClaim(ApiProtocol.ScopeClaim, scope));
            }
        });
        services.AddRateLimiter(options =>
        {
            // Bound all request concurrency before authentication touches the pool.
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(_ =>
                RateLimitPartition.GetConcurrencyLimiter("api", _ => new ConcurrencyLimiterOptions { PermitLimit = 16, QueueLimit = 0 }));
            options.OnRejected = (context, _) => new ValueTask(
                ResultHttpMapper.Problem(context.HttpContext, 429, ApiErrorCode.REQUEST_LIMIT_REACHED.ToString(), retryable: true).ExecuteAsync(context.HttpContext));
        });
    }
}
