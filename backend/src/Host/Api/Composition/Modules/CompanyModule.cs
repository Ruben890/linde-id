using Commons.Infrastructure.Persistence.Configuration;
using Commons.Contracts.Modules;
using Company.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace LindeId.Api.Composition.Modules;

internal sealed class CompanyModule : IModule
{
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        var connection = DatabaseConnection.Read(configuration);
        services.AddDbContext<CompanyDbContext>(options => options.UseNpgsql(connection));
        services.AddScoped<Company.Application.Interfaces.ICompanyDirectory, Company.Infrastructure.Persistence.Repositories.CompanyDirectory>();
        services.AddScoped<Company.Infrastructure.Security.CompanyProfileProtection>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        // Company provisioning is coordinated by authenticated Administration operations.
    }
}
