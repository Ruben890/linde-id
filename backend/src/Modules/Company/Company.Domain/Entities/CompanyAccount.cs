using Company.Domain.Enums;
using Company.Domain.ValueObjects;
namespace Company.Domain.Entities;

public sealed class CompanyAccount
{
    private CompanyAccount() { }

    public Guid Id { get; private set; }
    public Guid AppId { get; private set; }
    public App? Application { get; private set; }
    public DeploymentEnvironment Environment { get; private set; }
    public string? DocumentPolicy { get; private set; }
    public bool IsEnabled { get; private set; }
    public SessionLifetime Lifetime { get; private set; } = null!;

    public static CompanyAccount Create(SessionLifetime lifetime, DeploymentEnvironment environment = DeploymentEnvironment.Development) =>
        App.Create().CreateInitialEnvironment(lifetime, environment);

    internal static CompanyAccount CreateInitialEnvironment(App app, SessionLifetime lifetime, DeploymentEnvironment environment)
    {
        var account = New(app.Id, app.Id, lifetime, environment);
        account.Application = app;
        return account;
    }

    public static CompanyAccount CreateEnvironment(Guid appId, SessionLifetime lifetime, DeploymentEnvironment environment) =>
        New(Guid.NewGuid(), appId, lifetime, environment);

    private static CompanyAccount New(Guid id, Guid appId, SessionLifetime lifetime, DeploymentEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(lifetime);
        if (appId == Guid.Empty || !Enum.IsDefined(environment))
        {
            throw new ArgumentException("Invalid application environment.");
        }

        return new CompanyAccount { Id = id, AppId = appId, Environment = environment, IsEnabled = true, Lifetime = lifetime };
    }

    public void ChangeLifetime(SessionLifetime lifetime)
    {
        ArgumentNullException.ThrowIfNull(lifetime);
        Lifetime = lifetime;
    }

    public void SetDocumentPolicy(string? policy) => DocumentPolicy = policy;

    public void SetEnabled(bool enabled)
    {
        IsEnabled = enabled;
    }
}
