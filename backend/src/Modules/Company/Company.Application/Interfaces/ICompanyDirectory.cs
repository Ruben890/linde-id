using Company.Domain.Enums;
using Company.Application.DTOs.Companies;

namespace Company.Application.Interfaces;

public interface ICompanyDirectory
{
    Task<CompanyPage> ListAsync(string? search, bool? enabled, int page, CancellationToken cancellationToken, DeploymentEnvironment? environmentFilter = null);

    Task<CompanySummary?> FindCompanyAsync(Guid tenantId, CancellationToken cancellationToken);
}
