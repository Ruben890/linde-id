namespace Verification.Application.DTOs.Requests;

public sealed record SessionCaller(Guid TenantId, Guid CorrelationId, int LifetimeMinutes);
