using System.Net;
using System.Security.Cryptography;
using System.Text;
using Commons.Application.DTOs.Results;
using Commons.Contracts.Http;
using Commons.Contracts.Sessions.Responses;
using Commons.Presentation.Filters.Exceptions;
using Commons.Presentation.Filters.Results;
using Commons.Presentation.Routing.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Verification.Application.Configuration.Options;
using Verification.Application.DTOs.Liveness;
using Verification.Application.Services.Liveness;

namespace Verification.Presentation.Endpoints.Liveness;

public static class LivenessResultEndpoints
{
    public static void MapLivenessResult(this IEndpointRouteBuilder endpoints)
    {
        var options = endpoints.ServiceProvider.GetRequiredService<IOptions<LivenessResultOptions>>().Value;
        if (options.WorkerKeySha256.Length == 0)
        {
            return;
        }

        var expected = Convert.FromHexString(options.WorkerKeySha256);
        var group = endpoints.MapApiGroup("internal/liveness-results")
            .AddEndpointFilter<ExceptionEndpointFilter>().AddEndpointFilter<ResultEndpointFilter>()
            .RequireRateLimiting("document-workers");
        group.MapPost("", (ConfirmLiveness request, HttpContext context, LivenessResultService service, CancellationToken token) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var key = context.Request.Headers["X-Liveness-Worker-Key"].ToString();
            if (key.Length is < 32 or > 128 ||
                !CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(key)), expected))
            {
                return Task.FromResult(Result<SessionSnapshot>.Failure(HttpStatusCode.Unauthorized, "LIVENESS_WORKER_UNAUTHORIZED"));
            }
            return service.ConfirmAsync(request, (Guid)context.Items[ApiProtocol.CorrelationItem]!, token);
        });
    }
}
