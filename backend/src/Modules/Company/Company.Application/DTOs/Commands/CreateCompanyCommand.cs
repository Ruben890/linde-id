using Company.Domain.Enums;
using Company.Domain.ValueObjects;

namespace Company.Application.DTOs.Commands;

public sealed record CreateCompanyCommand(SessionLifetime Lifetime, ApiScope Scopes, TimeSpan KeyLifetime, Guid CorrelationId);
