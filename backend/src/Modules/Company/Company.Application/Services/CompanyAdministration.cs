using FluentValidation;
using Company.Application.DTOs.Commands;
using Company.Application.DTOs.Credentials;
using Company.Application.Interfaces.Credentials;
using Company.Application.Interfaces.Repositories;
using Company.Domain.Entities;
using Company.Domain.Enums;
using Company.Domain.ValueObjects;

namespace Company.Application.Services;

public sealed class CompanyAdministration(ICompanyAccountRepository tenants, IKeyMaterialGenerator keys, TimeProvider clock,
    IValidator<CreateCompanyCommand> createValidator, IValidator<RotateCredentialCommand> rotateValidator)
{
    public async Task<IssuedCredential> CreateAsync(SessionLifetime lifetime, ApiScope scopes, TimeSpan keyLifetime,
        Guid correlationId, CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(new CreateCompanyCommand(lifetime, scopes, keyLifetime, correlationId), cancellationToken);
        var tenant = CompanyAccount.Create(lifetime);
        var key = keys.Generate();
        var now = clock.GetUtcNow();
        var credential = ApiCredential.Create(key.CredentialId, tenant.Id, key.Hash, scopes, now, now.Add(keyLifetime));
        await tenants.CreateAsync(tenant, credential, correlationId, cancellationToken);
        return new IssuedCredential(tenant.Id, credential.Id, key.Plaintext);
    }

    public async Task<IssuedCredential> RotateAsync(Guid tenantId, Guid oldCredentialId, ApiScope scopes, TimeSpan keyLifetime,
        Guid correlationId, CancellationToken cancellationToken)
    {
        await rotateValidator.ValidateAndThrowAsync(new RotateCredentialCommand(tenantId, oldCredentialId, scopes, keyLifetime, correlationId), cancellationToken);
        var key = keys.Generate();
        var now = clock.GetUtcNow();
        var replacement = ApiCredential.Create(key.CredentialId, tenantId, key.Hash, scopes, now, now.Add(keyLifetime));
        await tenants.RotateAsync(tenantId, oldCredentialId, replacement, correlationId, cancellationToken);
        return new IssuedCredential(tenantId, replacement.Id, key.Plaintext);
    }
}
