using Company.Domain.Enums;

namespace Company.Application.DTOs.Commands;

public sealed record RotateCredentialCommand(Guid TenantId, Guid CredentialId, ApiScope Scopes, TimeSpan KeyLifetime, Guid CorrelationId);
