using Company.Domain.Entities;
using Company.Domain.ValueObjects;

namespace Company.Application.Interfaces.Repositories;

public interface ICompanyAccountRepository
{
    Task CreateAsync(CompanyAccount tenant, ApiCredential credential, Guid correlationId, CancellationToken cancellationToken);

    Task RotateAsync(Guid tenantId, Guid oldCredentialId, ApiCredential replacement, Guid correlationId, CancellationToken cancellationToken);

    Task RevokeAsync(Guid tenantId, Guid credentialId, Guid correlationId, CancellationToken cancellationToken);

    Task SetLifetimeAsync(Guid tenantId, SessionLifetime lifetime, Guid correlationId, CancellationToken cancellationToken);

    Task SetEnabledAsync(Guid tenantId, bool enabled, Guid correlationId, CancellationToken cancellationToken);
}
