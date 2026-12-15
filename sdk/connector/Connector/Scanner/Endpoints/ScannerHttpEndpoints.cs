using LindeId.Connector.Scanner.Configuration;
using LindeId.Connector.Scanner.Enums;
using LindeId.Connector.Scanner.Interfaces;
using LindeId.Connector.Scanner.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace LindeId.Connector.Scanner.Endpoints;

/// <summary>Rutas optativas de la API empresarial. No publica Admin ni rutas arbitrarias de la plataforma.</summary>
public static class ScannerHttpEndpoints
{
    /// <summary>Mapea el flujo Scanner bajo RoutePrefix; retorna el grupo para añadir límites de la empresa.</summary>
    public static RouteGroupBuilder MapLindeIdScanner(this IEndpointRouteBuilder endpoints)
    {
        var options = endpoints.ServiceProvider.GetRequiredService<ScannerHttpOptions>();
        var group = endpoints.MapGroup(options.RoutePrefix);
        group.MapGet("/company/scanner-csrf", (HttpContext context, IAntiforgery antiforgery) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return Results.Ok(new { token = antiforgery.GetAndStoreTokens(context).RequestToken });
        }).RequireAuthorization(options.AuthorizationPolicy);
        Map(group, "/company/verifications", ScannerOperation.CreateSession, false, options);
        Map(group, "/company/verifications/{verificationId:guid}/scanner-token", ScannerOperation.IssueToken, true, options);
        Map(group, "/company/verifications/{verificationId:guid}/pairing", ScannerOperation.IssuePairing, true, options);
        Map(group, "/scanner/pairing/redeem", ScannerOperation.RedeemPairing, false, options);
        foreach (var operation in new[] { ScannerOperation.ReadSession, ScannerOperation.SelectDocument, ScannerOperation.AuthorizeUpload, ScannerOperation.CancelSession, ScannerOperation.ReadEvents, ScannerOperation.ReadDocumentTags })
        {
            var suffix = operation switch
            {
                ScannerOperation.SelectDocument => "/document-profile",
                ScannerOperation.AuthorizeUpload => "/uploads/authorize",
                ScannerOperation.CancelSession => "/cancel",
                ScannerOperation.ReadEvents => "/events",
                ScannerOperation.ReadDocumentTags => "/document-tags",
                _ => string.Empty
            };
            Map(group, "/scanner/verifications/{verificationId:guid}" + suffix, operation, true, options);
        }
        return group;
    }

    private static void Map(RouteGroupBuilder group, string route, ScannerOperation operation, bool hasId, ScannerHttpOptions options)
    {
        var endpoint = group.MapMethods(route, [ScannerRoutes.IsGet(operation) ? "GET" : "POST"],
            (HttpContext context, ILindeIdScannerService service) => service.ExecuteAsync(context, operation,
                hasId ? Guid.Parse(context.Request.RouteValues["verificationId"]!.ToString()!) : null));
        if (ScannerRoutes.UsesApiKey(operation))
        {
            endpoint.RequireAuthorization(options.AuthorizationPolicy);
        }
        else
        {
            endpoint.AllowAnonymous();
        }
        // Las rutas de cámara verifican el Bearer de sesión en la plataforma, incluido tenant y expiración.
    }
}
