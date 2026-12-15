using LindeId.Api.Composition.Models;
using LindeId.Api.Composition.Modules;
using Commons.Contracts.Modules;
using ConnectorGateway.Composition;
using LindeId.Api.Configuration.Extensions;

namespace LindeId.Api.Composition.Extensions;

public static class ModuleCompositionExtensions
{
    public static ModulePlan AddPlatformModules(this WebApplicationBuilder builder)
    {
        List<IModule> modules = [new ConnectorGatewayModule(), new CompanyModule(), new AuthModule(), new VerificationModule()];

        // Registration is deterministic and local; IServiceCollection is configured before Build.
        foreach (var module in modules)
        {
            module.AddServices(builder.Services, builder.Configuration);
        }

        builder.AddBackgroundProcessing();
        return new ModulePlan(modules.AsReadOnly());
    }
}
