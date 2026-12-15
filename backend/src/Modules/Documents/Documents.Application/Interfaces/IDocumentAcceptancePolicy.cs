using Documents.Domain.Enums;

namespace Documents.Application.Interfaces;

public interface IDocumentAcceptancePolicy
{
    Task<bool> AllowsAsync(Guid tenantId, string country, DocumentKind kind, string? tag,
        CancellationToken cancellationToken);
}
