using Verification.Application.Enums;
using System.Globalization;
using System.Net;
using LindeId.Api.Streaming;
using Commons.Application.DTOs.Results;
using Commons.Contracts.Http;
using Commons.Presentation.Filters.Exceptions;
using Commons.Presentation.Filters.Results;
using Commons.Presentation.Routing.Extensions;
using Auth.Application.Interfaces.Authentication;
using Verification.Application.Interfaces.Events;
namespace LindeId.Api.Endpoints.Streaming;

public static class SessionEventEndpoints
{
    public static void MapSessionEventEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapApiGroup("verifications").RequireAuthorization(ApiProtocol.ReadScope)
            .AddEndpointFilter<ExceptionEndpointFilter>().AddEndpointFilter<ResultEndpointFilter>()
            .MapGet("/{verificationId:guid}/events", OpenAsync);
    }

    private static async Task<object> OpenAsync(Guid verificationId, HttpContext context, IProgressReader reader,
        IApiKeyAuthenticator authenticator, TimeProvider clock)
    {
        var tenantId = Guid.Parse(context.User.FindFirst(ApiProtocol.TenantClaim)!.Value);
        var expiry = await reader.SessionExpiryAsync(tenantId, verificationId, context.RequestAborted);
        if (expiry is null)
        {
            return Result<bool>.Failure(HttpStatusCode.NotFound, CaptureError.SESSION_NOT_FOUND.ToString());
        }
        if (expiry <= clock.GetUtcNow())
        {
            return Result<bool>.Failure(HttpStatusCode.Gone, SessionError.SESSION_EXPIRED.ToString());
        }
        var text = context.Request.Headers["Last-Event-ID"].ToString();
        long cursor = 0;
        if (text.Length != 0 && (!long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out cursor) || cursor < 0))
        {
            return Result<bool>.Failure(HttpStatusCode.BadRequest, ApiErrorCode.INVALID_REQUEST.ToString());
        }
        if (cursor > await reader.LatestAsync(tenantId, verificationId, context.RequestAborted))
        {
            return Result<bool>.Failure(HttpStatusCode.Conflict, CaptureError.EVENT_CURSOR_INVALID.ToString());
        }
        var authorization = context.Request.Headers.Authorization.ToString();
        return new SessionEventStream(tenantId, verificationId, cursor, expiry.Value,
            reader, async token =>
            {
                var identity = await authenticator.AuthenticateAsync(authorization[(ApiProtocol.Scheme.Length + 1)..], token);
                return identity is not null && identity.TenantId == tenantId && identity.Scopes.HasFlag(Company.Domain.Enums.ApiScope.VerificationRead);
            }, clock);
    }
}
