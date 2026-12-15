namespace Auth.Domain.Entities;

public sealed class Administrator
{
    private Administrator()
    {
    }

    public Guid Id { get; private set; }
    public string LoginHash { get; private set; } = string.Empty;
    public string ProtectedUsername { get; private set; } = string.Empty;
    public bool IsManagedUser { get; private set; }
    public Guid? TenantId { get; private set; }
    public string PasswordHash { get; private set; } = string.Empty;
    public Guid SecurityStamp { get; private set; }
    public int FailedAttempts { get; private set; }
    public DateTimeOffset? LockedUntil { get; private set; }
    public long Version { get; private set; }

    public static Administrator Create(string username, string hash, string protectedUsername, Guid? tenantId = null, bool isManagedUser = false)
    {
        if (string.IsNullOrWhiteSpace(username) || username.Length > 100 || string.IsNullOrWhiteSpace(hash))
        {
            throw new ArgumentException("Invalid administrator.");
        }

        return new Administrator
        {
            Id = Guid.NewGuid(),
            LoginHash = username,
            ProtectedUsername = protectedUsername,
            TenantId = tenantId,
            IsManagedUser = isManagedUser,
            PasswordHash = hash,
            SecurityStamp = Guid.NewGuid(),
            Version = 1
        };
    }

    public void RecordLogin(bool success, DateTimeOffset now)
    {
        FailedAttempts = success ? 0 : FailedAttempts + 1;
        LockedUntil = null;
        if (FailedAttempts >= 5)
        {
            LockedUntil = now.AddMinutes(5);
            FailedAttempts = 0;
        }

        Version++;
    }

    public void ChangePassword(string hash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hash);
        PasswordHash = hash;
        FailedAttempts = 0;
        LockedUntil = null;
        SecurityStamp = Guid.NewGuid();
        Version++;
    }
}
