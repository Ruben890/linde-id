using System.Net;
using Verification.Application.Enums;
using Commons.Application.DTOs.Results;
using Commons.Contracts.Sessions.Responses;

namespace Verification.Application.Services.Results;

internal static class SessionResults
{
    public static Result<SessionSnapshot> Failure(SessionError error)
    {
        var statusCode = error switch
        {
            SessionError.SESSION_NOT_FOUND => HttpStatusCode.NotFound,
            SessionError.SESSION_EXPIRED => HttpStatusCode.Gone,
            SessionError.INVALID_REQUEST => HttpStatusCode.BadRequest,
            _ => HttpStatusCode.Conflict
        };
        return Result<SessionSnapshot>.Failure(statusCode, error.ToString());
    }
}
