using Auth.Domain.Entities;

namespace Auth.Application.Interfaces.Repositories;

public interface IAdministratorRepository
{
    Task<Administrator?> FindAsync(string username, CancellationToken cancellationToken);
    Task<Administrator?> FindAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> IsTenantEnabledAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(CancellationToken cancellationToken);
    Task<bool> CreateInitialAsync(Administrator administrator, CancellationToken cancellationToken);
    Task<bool> SaveAsync(CancellationToken cancellationToken);
}
