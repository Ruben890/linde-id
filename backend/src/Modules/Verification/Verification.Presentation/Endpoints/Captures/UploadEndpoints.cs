using Commons.Contracts.Http;
using Commons.Presentation.Filters.Exceptions;
using Commons.Presentation.Filters.Results;
using Commons.Presentation.Routing.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Verification.Application.DTOs.Captures;
using Verification.Application.Services.Captures;
using Verification.Presentation.DTOs.Captures;
using Verification.Presentation.Mapping.Requests;
using Verification.Application.DTOs.Scanner;
using Verification.Application.Services.Scanner;
using Verification.Presentation.DTOs.Scanner;
namespace Verification.Presentation.Endpoints.Captures;

public static class UploadEndpoints
{
    public static void MapUploadEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapApiGroup("verifications").RequireAuthorization(ApiProtocol.CreateScope)
            .AddEndpointFilter<ExceptionEndpointFilter>().AddEndpointFilter<ResultEndpointFilter>();
        group.MapPost("/{verificationId:guid}/document-profile", (Guid verificationId, ScannerDocumentSelectionRequest request,
            HttpContext context, ScannerDocumentSelectionService service) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var caller = SessionHttpRequestMapper.Caller(context);
            return service.SelectAsync(new SelectScannerDocument(caller.TenantId, verificationId, caller.CorrelationId,
                request.DocumentProfile, request.DocumentNumber), context.RequestAborted);
        });
        group.MapPost("/{verificationId:guid}/uploads/authorize", (Guid verificationId, UploadRequest request,
                HttpContext context, UploadAuthorizationService service, CancellationToken cancellationToken) =>
                service.AuthorizeAsync(new AuthorizeCaptureCommand(SessionHttpRequestMapper.Caller(context), verificationId,
                    request.Side, request.Length, request.Sha256, request.ContentType,
                    SessionHttpRequestMapper.Key(context)), cancellationToken));
    }
}
