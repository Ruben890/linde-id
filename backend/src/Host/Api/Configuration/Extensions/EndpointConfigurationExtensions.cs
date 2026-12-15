using LindeId.Api.Endpoints.Administration;
using ConnectorGateway.Presentation.Endpoints;
using Administration.Presentation.Endpoints;
using LindeId.Api.Endpoints.Scanner;
using LindeId.Api.Endpoints.Storage;
using LindeId.Api.Endpoints.Streaming;
using LindeId.Api.Composition.Models;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace LindeId.Api.Configuration.Extensions;

public static class EndpointConfigurationExtensions
{
    public static WebApplication MapApiEndpoints(this WebApplication app, ModulePlan plan)
    {
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
        app.MapHealthChecks("/health/ready");
        foreach (var module in plan.Modules)
        {
            module.MapEndpoints(app);
        }

        app.MapStorageUploadEndpoints();
        app.MapSessionEventEndpoints();

        app.MapScannerEndpoints();
        app.MapConnectorGateway();
        app.MapDocumentTagCatalog();
        if (app.Services.GetRequiredService<ConnectorGateway.Application.Configuration.DocumentDispatchOptions>().WorkerKeySha256.Length > 0)
        {
            app.MapDocumentObservations();
        }
        app.MapConnectorAdministration();
        app.MapDocumentCatalogAdministration();
        app.MapAdministration();
        app.MapWorkspaceAdministration();
        app.MapGet("/admin/config", (Microsoft.Extensions.Options.IOptions<Commons.Presentation.Configuration.Options.ApiVersionOptions> options, HttpContext context) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return Results.Json(new
            {
                apiVersion = options.Value.Version
            });
        });
        return app;
    }

}
