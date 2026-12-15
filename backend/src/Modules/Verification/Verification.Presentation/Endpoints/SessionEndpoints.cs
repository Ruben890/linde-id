using Commons.Presentation.Routing.Extensions;
using Commons.Presentation.Filters.Exceptions;
using Verification.Application.Enums;
using Verification.Application.Services;
using Commons.Application.DTOs.Results;
using Commons.Presentation.Filters.Results;
using Commons.Contracts.Http;
using Commons.Contracts.Sessions.Requests;
using Commons.Contracts.Sessions.Responses;
using Verification.Presentation.Filters.Sessions;
using Verification.Presentation.Mapping.Requests;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Verification.Presentation.Endpoints;

public static class SessionEndpoints
{
    public static void MapSessionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapApiGroup("verifications").RequireAuthorization()
            .AddEndpointFilter<ExceptionEndpointFilter>()
            .AddEndpointFilter<ResultEndpointFilter>()
            .AddEndpointFilter<SessionResponseMetadataFilter>();
        group.MapPost("", Create).RequireAuthorization(ApiProtocol.CreateScope);
        group.MapGet("/{verificationId:guid}", Get).RequireAuthorization(ApiProtocol.ReadScope);
        group.MapPost("/{verificationId:guid}/resume", Resume).RequireAuthorization(ApiProtocol.ResumeScope);
        group.MapPost("/{verificationId:guid}/cancel", Cancel).RequireAuthorization(ApiProtocol.CancelScope);
    }

    private static Task<Result<SessionSnapshot>> Create(CreateSessionRequest request, HttpContext context, SessionService service, CancellationToken cancellationToken) =>
        service.CreateAsync(SessionHttpRequestMapper.Caller(context), request.ExternalReference, SessionHttpRequestMapper.Key(context), cancellationToken);

    private static Task<Result<SessionSnapshot>> Get(Guid verificationId, HttpContext context, SessionService service, CancellationToken cancellationToken)
    {
        var caller = SessionHttpRequestMapper.Caller(context);
        return service.GetAsync(caller.TenantId, verificationId, caller.CorrelationId, cancellationToken);
    }

    private static Task<Result<SessionSnapshot>> Resume(Guid verificationId, HttpContext context, SessionService service, CancellationToken cancellationToken) =>
        Change(context, service, SessionOperation.Resume, verificationId, cancellationToken);

    private static Task<Result<SessionSnapshot>> Cancel(Guid verificationId, HttpContext context, SessionService service, CancellationToken cancellationToken) =>
        Change(context, service, SessionOperation.Cancel, verificationId, cancellationToken);

    private static Task<Result<SessionSnapshot>> Change(HttpContext context, SessionService service, SessionOperation operation, Guid id, CancellationToken cancellationToken)
    {
        if (!SessionHttpRequestMapper.TryExpectedSessionVersion(context, out var version, out var error))
        {
            return Task.FromResult(error!);
        }

        return service.ChangeAsync(SessionHttpRequestMapper.Caller(context), id, version, operation,
            SessionHttpRequestMapper.Key(context), cancellationToken);
    }
}
