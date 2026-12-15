using Company.Domain.Enums;
using Administration.Application.DTOs.Commands;
using Company.Application.DTOs.Companies;
using Commons.Application.DTOs.Results;

namespace Administration.Application.Interfaces.Repositories;

public interface IAdminData : Auth.Application.Interfaces.Credentials.ICredentialAccess
{
    Task<IReadOnlyList<Auth.Application.DTOs.Authentication.ReaderSummary>> ReadersAsync(Guid tenant, CancellationToken ct);
    Task<CompanyPage> ListAsync(string? search, bool? enabled, int page, CancellationToken ct, DeploymentEnvironment? environmentFilter = null);
    Task<CompanySummary?> FindCompanyAsync(Guid tenantId, CancellationToken ct);
    Task<Result<OperationReceipt>> ExecuteAsync(AdminCommand command, Guid actor, string operationKey, Guid correlation, CancellationToken ct);
}
