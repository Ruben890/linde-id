using Auth.Application.DTOs.Credentials;
using Commons.Application.DTOs.Results;

namespace Auth.Application.Interfaces.Credentials;

public interface ICredentialAccess
{
    Task<IReadOnlyList<CredentialSummary>> CredentialsAsync(Guid tenantId, CancellationToken cancellationToken);

    Task<Result<string>> CopyAsync(Guid tenantId, Guid credentialId, Guid actor, Guid correlation, CancellationToken cancellationToken);
}
