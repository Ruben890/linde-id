using Commons.Application.DTOs.Results;
using ConnectorGateway.Application.DTOs;

namespace ConnectorGateway.Application.Interfaces;
public interface IConnectorAdministration
{
    Task<IReadOnlyList<ConnectorKeySummary>> ListAsync(Guid tenant, CancellationToken ct);
    Task<Result<ConnectorKeySummary>> IssueAsync(ConnectorKeyCommand command, Guid actor, Guid correlation, Guid operation, CancellationToken ct);
    Task<Result<bool>> RevokeAsync(Guid tenant, Guid credential, Guid actor, Guid correlation, CancellationToken ct);
    Task<Result<string>> CopyAsync(Guid tenant, Guid credential, Guid actor, Guid correlation, CancellationToken ct);
}
