namespace Verification.Application.Interfaces.Scanner;

public interface IScannerParentAccess
{
    Task<bool> IsActiveAsync(Guid tenantId, Guid credentialId, CancellationToken cancellationToken);
}
