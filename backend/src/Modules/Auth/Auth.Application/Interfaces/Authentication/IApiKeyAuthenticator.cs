using Auth.Application.DTOs.Authentication;

namespace Auth.Application.Interfaces.Authentication;

public interface IApiKeyAuthenticator
{
    Task<AuthenticatedTenant?> ValidateAsync(Guid credentialId, CancellationToken cancellationToken);

    Task<AuthenticatedTenant?> AuthenticateAsync(string apiKey, CancellationToken cancellationToken);
}
