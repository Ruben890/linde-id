namespace ConnectorGateway.Application.DTOs;
public sealed record ConnectorKeyCommand(Guid TenantId, Guid? ReplaceCredentialId, int Days = 30);
