using Company.Domain.Enums;

namespace Company.Domain.Entities;
public sealed class ApiCredential
{
    private ApiCredential()
    {
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public string KeyHash { get; private set; } = string.Empty;
    public DeploymentEnvironment Environment { get; private set; }
    public ApiScope Scopes { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }

    public static ApiCredential Create(Guid id, Guid tenantId, string keyHash, ApiScope scopes, DateTimeOffset now, DateTimeOffset expiresAt, DeploymentEnvironment environment = DeploymentEnvironment.Development)
    {
        if (id == Guid.Empty || tenantId == Guid.Empty || keyHash.Length != 64 || !keyHash.All(char.IsAsciiHexDigit) || scopes == ApiScope.None || (scopes & ~ApiScope.AllVerifications) != ApiScope.None || expiresAt <= now)
        {
            throw new ArgumentException("Invalid credential parameters.");
        }

        return new ApiCredential
        {
            Id = id,
            TenantId = tenantId,
            KeyHash = keyHash,
            Scopes = scopes,
            ExpiresAt = expiresAt,
            Environment = environment
        };
    }

    public void Revoke(DateTimeOffset now)
    {
        RevokedAt ??= now;
    }
}
