using Company.Domain.Enums;

namespace Auth.Application.DTOs.Authentication;

public sealed record AuthenticatedTenant(Guid TenantId, Guid CredentialId, ApiScope Scopes, int LifetimeMinutes);
