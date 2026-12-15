using Microsoft.AspNetCore.Mvc;
using LindeId.Api.Endpoints.Scanner.Liveness;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Auth.Presentation.Security.Scanner;
using Commons.Application.DTOs.Results;
using Commons.Contracts.Http;
using Commons.Presentation.Filters.Exceptions;
using Commons.Presentation.Filters.Results;
using Commons.Presentation.Routing.Extensions;
using System.Net;
using Verification.Application.Configuration;
using Verification.Application.DTOs.Captures;
using Verification.Application.DTOs.Scanner;
using Verification.Application.Enums;
using Verification.Application.Services;
using Verification.Application.Services.Captures;
using Verification.Application.Services.Scanner;
using Verification.Domain.Enums.Scanner;
using Verification.Presentation.DTOs.Captures;
using Verification.Presentation.DTOs.Scanner;
using Verification.Presentation.Mapping.Requests;

namespace LindeId.Api.Endpoints.Scanner;

public static class ScannerEndpoints
{
    public static void MapScannerEndpoints(this IEndpointRouteBuilder endpoints)
    {
        if (endpoints.ServiceProvider.GetService<ScannerPolicy>() is null)
        {
            return;
        }

        var issuer = endpoints.MapApiGroup("verifications").RequireAuthorization(ApiProtocol.CreateScope)
            .AddEndpointFilter<ExceptionEndpointFilter>().AddEndpointFilter<ResultEndpointFilter>();

        issuer.MapPost("/{verificationId:guid}/scanner-token", (Guid verificationId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ScannerGrantRequest? request, HttpContext context, ScannerGrantService service) =>
            Issue(verificationId, ScannerGrantKind.Token, request, context, service));

        issuer.MapPost("/{verificationId:guid}/pairing", (Guid verificationId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ScannerGrantRequest? request, HttpContext context, ScannerGrantService service) =>
            Issue(verificationId, ScannerGrantKind.Pairing, request, context, service));

        var group = endpoints.MapApiGroup("scanner").RequireCors(ScannerProtocol.Policy)
            .AddEndpointFilter<ExceptionEndpointFilter>().AddEndpointFilter<ResultEndpointFilter>();

        group.MapPost("/pairing/redeem", (PairingRedemptionRequest request, HttpContext context, ScannerGrantService service) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return service.RedeemAsync(request.Code ?? string.Empty, SessionHttpRequestMapper.Key(context),
                (Guid)context.Items[ApiProtocol.CorrelationItem]!, context.RequestAborted);
        });

        var session = group.MapGroup("/verifications/{verificationId:guid}").RequireAuthorization(ScannerProtocol.Policy)
            .AddEndpointFilter(async (invocation, next) =>
            {
                var context = invocation.HttpContext;
                context.Response.Headers.CacheControl = "no-store";
                if (!Guid.TryParse(context.Request.RouteValues["verificationId"]?.ToString(), out var id) ||
                    context.User.FindFirst(ScannerProtocol.SessionClaim)?.Value != id.ToString())
                {
                    return Result<bool>.Failure(HttpStatusCode.NotFound, SessionError.SESSION_NOT_FOUND.ToString());
                }
                return await next(invocation);
            });

        session.MapGet("", (Guid verificationId, HttpContext context, SessionService service) =>
        {
            var caller = SessionHttpRequestMapper.Caller(context);
            return service.GetAsync(caller.TenantId, verificationId, caller.CorrelationId, context.RequestAborted);
        });

        session.MapPost("/uploads/authorize", async (Guid verificationId, UploadRequest request,
            HttpContext context, UploadAuthorizationService service, IHostEnvironment environment, ILoggerFactory loggers) =>
        {
            var result = await service.AuthorizeAsync(new AuthorizeCaptureCommand(SessionHttpRequestMapper.Caller(context),
                verificationId, request.Side, request.Length, request.Sha256, request.ContentType,
                SessionHttpRequestMapper.Key(context)), context.RequestAborted);
            if (result.IsSuccess && result.Value is { } upload)
            {
                ScannerDeviceDiagnostics.CaptureAuthorized(context, environment, loggers, verificationId, upload);
            }
            return result;
        });

        session.MapPost("/cancel", async (Guid verificationId, HttpContext context, SessionService service) =>
        {
            if (!SessionHttpRequestMapper.TryExpectedSessionVersion(context, out var version, out var error))
            {
                return error!;
            }
            return await service.ChangeAsync(SessionHttpRequestMapper.Caller(context), verificationId, version,
                SessionOperation.Cancel, SessionHttpRequestMapper.Key(context), context.RequestAborted);
        });

        session.MapPost("/retry-document", (Guid verificationId, HttpContext context, SessionService service) =>
        {
            if (!SessionHttpRequestMapper.TryExpectedSessionVersion(context, out var version, out var error))
            {
                return Task.FromResult(error!);
            }
            return service.ChangeAsync(SessionHttpRequestMapper.Caller(context), verificationId, version,
                SessionOperation.RetryDocument, SessionHttpRequestMapper.Key(context), context.RequestAborted);
        });

        session.MapGet("/events", ScannerStreamEndpoint.OpenAsync);
        if (endpoints.ServiceProvider.GetRequiredService<IHostEnvironment>().IsDevelopment() &&
            endpoints.ServiceProvider.GetService<ScannerLivenessToken>() is not null)
        {
            session.MapScannerLiveness();
        }

        session.MapPost("/document-profile", (Guid verificationId, ScannerDocumentSelectionRequest request,
            HttpContext context, ScannerDocumentSelectionService service) =>
        {
            var caller = SessionHttpRequestMapper.Caller(context);
            return service.SelectAsync(new SelectScannerDocument(caller.TenantId, verificationId,
                caller.CorrelationId, request.DocumentProfile, request.DocumentNumber), context.RequestAborted);
        });
    }

    private static Task<Result<ScannerCredential>> Issue(Guid id, ScannerGrantKind kind, ScannerGrantRequest? request, HttpContext context, ScannerGrantService service)
    {
        context.Response.Headers.CacheControl = "no-store";
        var caller = SessionHttpRequestMapper.Caller(context);
        return service.IssueAsync(new IssueScannerGrant(caller.TenantId, id, Guid.Parse(context.User.FindFirst(ApiProtocol.CredentialClaim)!.Value),
            caller.CorrelationId, kind, SessionHttpRequestMapper.Key(context), request?.DocumentProfile, request?.ValidityMinutes), context.RequestAborted);
    }
}
