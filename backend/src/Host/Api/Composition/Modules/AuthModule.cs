using Auth.Application.Interfaces.Authentication;
using Auth.Infrastructure.Security.Authentication;
using Auth.Presentation.Security.Configuration;
using Commons.Contracts.Modules;

namespace LindeId.Api.Composition.Modules;

internal sealed class AuthModule : IModule
{
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSessionSecurity();
        services.AddScoped<IApiKeyAuthenticator, ApiKeyAuthenticator>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        // Portal sessions are mapped with their public/private route policies by host composition.
    }
}
