using Company.Domain.Enums;

namespace Company.Application.DTOs.Companies;

public sealed record CompanySummary(Guid Id, string Name, bool IsEnabled, int SessionMinutes, int ActiveCredentials, string? Address = null, string? Website = null, string? Rnc = null, Guid? AppId = null, DeploymentEnvironment? Environment = null);
