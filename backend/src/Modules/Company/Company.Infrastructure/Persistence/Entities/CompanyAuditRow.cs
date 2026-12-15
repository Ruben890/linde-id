using Company.Application.Enums.Auditing;

namespace Company.Infrastructure.Persistence.Entities;

public sealed class CompanyAuditRow
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid? CredentialId { get; set; }
    public Guid CorrelationId { get; set; }
    public CompanyAuditAction Action { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
}
