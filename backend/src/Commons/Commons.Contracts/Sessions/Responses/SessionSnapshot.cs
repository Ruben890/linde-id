namespace Commons.Contracts.Sessions.Responses;

public sealed record SessionSnapshot(
    Guid TenantId, Guid VerificationId, string Status, int AttemptNumber, long Version,
    DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt);
