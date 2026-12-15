using Auth.Application.DTOs.Authentication;
using Commons.Application.DTOs.Results;

namespace Auth.Application.Interfaces.Services;

public interface IAdministratorRecovery
{
    Task<Result<bool>> ResetAsync(RecoveryRequest request, string operationsKey, Guid correlationId, CancellationToken cancellationToken);
}
