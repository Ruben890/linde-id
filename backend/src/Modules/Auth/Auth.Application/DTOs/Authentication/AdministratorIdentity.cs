namespace Auth.Application.DTOs.Authentication;

public sealed record AdministratorIdentity(Guid Id, string Username, Guid SecurityStamp, Guid? TenantId, bool IsManagedUser);
