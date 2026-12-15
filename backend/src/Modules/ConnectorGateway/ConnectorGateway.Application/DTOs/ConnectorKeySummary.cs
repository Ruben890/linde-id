namespace ConnectorGateway.Application.DTOs;
public sealed record ConnectorKeySummary(Guid Id, Guid ConnectorId, DateTimeOffset ExpiresAt, bool Revoked, DateTimeOffset LastSeenAt);
