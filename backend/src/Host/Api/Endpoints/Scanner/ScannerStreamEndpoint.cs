using System.Globalization;
using System.Net;
using Auth.Presentation.Security.Scanner;
using LindeId.Api.Streaming;
using Commons.Application.DTOs.Results;
using Commons.Contracts.Http;
using Verification.Application.Enums;
using Verification.Application.Interfaces.Events;
using Verification.Application.Services.Scanner;

namespace LindeId.Api.Endpoints.Scanner;

public static class ScannerStreamEndpoint
{
    public static async Task<object> OpenAsync(Guid verificationId, HttpContext context, IProgressReader reader,
        ScannerGrantService grants, TimeProvider clock)
    {
        var tenant = Guid.Parse(context.User.FindFirst(ApiProtocol.TenantClaim)!.Value);
        var expiry = DateTimeOffset.FromUnixTimeSeconds(long.Parse(context.User.FindFirst(ScannerProtocol.ExpiryClaim)!.Value, CultureInfo.InvariantCulture));
        var header = context.Request.Headers["Last-Event-ID"].ToString();
        long cursor = 0;
        if (header.Length != 0 && (!long.TryParse(header, NumberStyles.None, CultureInfo.InvariantCulture, out cursor) || cursor < 0))
        {
            return Result<bool>.Failure(HttpStatusCode.BadRequest, ApiErrorCode.INVALID_REQUEST.ToString());
        }
        if (cursor > await reader.LatestAsync(tenant, verificationId, context.RequestAborted))
        {
            return Result<bool>.Failure(HttpStatusCode.Conflict, CaptureError.EVENT_CURSOR_INVALID.ToString());
        }
        var token = context.Request.Headers.Authorization.ToString()[7..];
        return new SessionEventStream(tenant, verificationId, cursor, expiry, reader, async cancellationToken =>
        {
            var access = await grants.AuthenticateAsync(token, cancellationToken);
            return access is not null && access.TenantId == tenant && access.VerificationId == verificationId;
        }, clock);
    }
}
