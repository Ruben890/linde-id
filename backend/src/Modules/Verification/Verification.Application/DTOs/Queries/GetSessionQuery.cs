namespace Verification.Application.DTOs.Queries;

public sealed record GetSessionQuery(Guid TenantId, Guid VerificationId, Guid CorrelationId);
