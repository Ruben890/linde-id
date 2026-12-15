using Company.Domain.Enums;

namespace Auth.Application.DTOs.Credentials;

public sealed record CredentialSummary(Guid Id, ApiScope Scopes, DateTimeOffset ExpiresAt, bool Revoked, DeploymentEnvironment Environment, bool CanCopy);
