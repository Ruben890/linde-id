using Commons.Contracts.Modules;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ConnectorGateway.Composition;

// Gateway transport registration is coordinated by the API host.
public sealed class ConnectorGatewayModule : IModule
{
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        // Runtime services are registered by the host configuration.
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        // Endpoints are mapped by the host configuration.
    }
}
