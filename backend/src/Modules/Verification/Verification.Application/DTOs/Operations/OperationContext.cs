using Verification.Application.Enums;
namespace Verification.Application.DTOs.Operations;

public sealed record OperationContext(Guid TenantId, Guid CorrelationId, string KeyHash, string RequestHash, SessionOperation Operation);
