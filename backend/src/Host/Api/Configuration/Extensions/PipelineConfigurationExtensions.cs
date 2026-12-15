using LindeId.Api.Middleware.Telemetry;
using Auth.Presentation.Security.Scanner;
using System.Net;
using LindeId.Api.Middleware;
using Commons.Contracts.Http;
using Commons.Presentation.Mapping.Results;
using Microsoft.AspNetCore.Diagnostics;

namespace LindeId.Api.Configuration.Extensions;

public static class PipelineConfigurationExtensions
{
    public static WebApplication UseApiPipeline(this WebApplication app)
    {
        app.UseMiddleware<RequestTelemetryMiddleware>();
        app.UseMiddleware<CorrelationMiddleware>();
        app.Use(async (context, next) =>
        {
            if (!app.Environment.IsDevelopment() && !context.Request.IsHttps)
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }

            await next(context);
        });
        app.UseExceptionHandler(new ExceptionHandlerOptions { SuppressDiagnosticsCallback = _ => true });
        app.UseStatusCodePages(WriteStatusCodeProblemAsync);
        app.UseCors(ScannerProtocol.Policy);

        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();

        return app;
    }

    private static Task WriteStatusCodeProblemAsync(StatusCodeContext status)
    {
        var context = status.HttpContext;
        var code = (HttpStatusCode)context.Response.StatusCode switch
        {
            HttpStatusCode.NotFound => ApiErrorCode.ROUTE_NOT_FOUND,
            HttpStatusCode.MethodNotAllowed => ApiErrorCode.METHOD_NOT_ALLOWED,
            _ => ApiErrorCode.HTTP_ERROR
        };
        return ResultHttpMapper.Problem(context, context.Response.StatusCode, code.ToString()).ExecuteAsync(context);
    }
}
