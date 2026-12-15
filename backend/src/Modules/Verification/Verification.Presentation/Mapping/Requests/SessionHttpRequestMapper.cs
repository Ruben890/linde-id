using System.Globalization;
using System.Net;
using Verification.Application.DTOs.Requests;
using Commons.Application.DTOs.Results;
using Commons.Contracts.Http;
using Commons.Contracts.Sessions.Responses;
using Microsoft.AspNetCore.Http;

namespace Verification.Presentation.Mapping.Requests;

public static class SessionHttpRequestMapper
{
    public static SessionCaller Caller(HttpContext context) => new(
        Guid.Parse(context.User.FindFirst(ApiProtocol.TenantClaim)!.Value),
        (Guid)context.Items[ApiProtocol.CorrelationItem]!,
        int.Parse(context.User.FindFirst(ApiProtocol.LifetimeClaim)!.Value, CultureInfo.InvariantCulture));

    public static string Key(HttpContext context) => context.Request.Headers[ApiProtocol.IdempotencyHeader].ToString();

    public static bool TryExpectedSessionVersion(HttpContext context, out long version, out Result<SessionSnapshot>? error)
    {
        version = 0;
        error = null;
        if (context.Request.ContentLength > 0 || context.Request.Headers.TransferEncoding.Count > 0)
        {
            error = Result<SessionSnapshot>.Failure(HttpStatusCode.BadRequest, ApiErrorCode.INVALID_REQUEST.ToString());
            return false;
        }

        var header = context.Request.Headers[ApiProtocol.VersionHeader].ToString();
        if (header.Length == 0)
        {
            error = Result<SessionSnapshot>.Failure(HttpStatusCode.PreconditionRequired, ApiErrorCode.PRECONDITION_REQUIRED.ToString());
            return false;
        }

        if (header.Length < 3 || header[0] != '"' || header[^1] != '"' ||
            !long.TryParse(header.AsSpan(1, header.Length - 2), NumberStyles.None, CultureInfo.InvariantCulture, out version) || version < 1)
        {
            error = Result<SessionSnapshot>.Failure(HttpStatusCode.BadRequest, ApiErrorCode.INVALID_REQUEST.ToString());
            return false;
        }

        return true;
    }
}
