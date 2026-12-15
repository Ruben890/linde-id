using Commons.Presentation.Configuration.Options;
using Commons.Presentation.Diagnostics.Filters;
using Commons.Presentation.Diagnostics.Interfaces;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Commons.Presentation.Routing.Extensions;

public static class ApiRoutingExtensions
{
    public static RouteGroupBuilder MapApiGroup(this IEndpointRouteBuilder endpoints, string resource, string prefix = "")
    {
        var options = endpoints.ServiceProvider.GetRequiredService<IOptions<ApiVersionOptions>>().Value;
        var group = endpoints.MapGroup($"{prefix}/{options.Version}/{resource}");
        if (endpoints.ServiceProvider.GetService<IHttpBodyDiagnostics>() is { } diagnostics)
        {
            group.AddEndpointFilter(new HttpBodyDiagnosticFilter(diagnostics));
        }
        return group;
    }
}
