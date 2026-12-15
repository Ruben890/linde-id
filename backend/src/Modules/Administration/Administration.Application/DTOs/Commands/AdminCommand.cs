using System.Text.Json.Serialization;
using Administration.Application.Enums;
using Company.Domain.Enums;

namespace Administration.Application.DTOs.Commands;

public sealed record AdminCommand(AdminAction Action, Guid? TenantId = null, Guid? CredentialId = null, string? Name = null, int SessionMinutes = 30, int KeyDays = 30, ApiScope Scopes = ApiScope.AllVerifications, string? Username = null, string? Password = null, Guid? AccountId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Address = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Website = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Rnc = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DeploymentEnvironment? Environment = null);
