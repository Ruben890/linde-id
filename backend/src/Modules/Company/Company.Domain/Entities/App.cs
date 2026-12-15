using Company.Domain.Enums;
using Company.Domain.ValueObjects;

namespace Company.Domain.Entities;

public sealed class App
{
    private App() { }

    public Guid Id { get; private set; }

    public static App Create() => new() { Id = Guid.NewGuid() };

    public CompanyAccount CreateInitialEnvironment(SessionLifetime lifetime, DeploymentEnvironment environment) =>
        CompanyAccount.CreateInitialEnvironment(this, lifetime, environment);
}
