using Auth.Application.Interfaces.Authentication;
using Company.Domain.Enums;
using Verification.Application.Interfaces.Scanner;

namespace Auth.Presentation.Security.Scanner;

public sealed class ScannerParentAccess(IApiKeyAuthenticator credentials) : IScannerParentAccess
{
    public async Task<bool> IsActiveAsync(Guid tenantId, Guid credentialId, CancellationToken cancellationToken)
    {
        var identity = await credentials.ValidateAsync(credentialId, cancellationToken);
        return identity is not null && identity.TenantId == tenantId && identity.Scopes.HasFlag(ApiScope.AllVerifications);
    }
}
