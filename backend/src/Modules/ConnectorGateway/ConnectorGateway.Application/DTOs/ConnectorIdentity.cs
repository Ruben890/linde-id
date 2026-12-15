namespace ConnectorGateway.Application.DTOs;
public sealed record ConnectorIdentity(Guid TenantId, Guid ConnectorId, Guid CredentialId);
