namespace Administration.Application.DTOs.Commands;
public sealed record OperationReceipt(Guid TenantId, Guid? CredentialId = null, Guid? AccountId = null);
