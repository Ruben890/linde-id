using Auth.Application.Interfaces.Repositories;
using Auth.Application.Configuration;
using Commons.Application.Interfaces.Security;
using Auth.Application.Interfaces.Security;
using Auth.Domain.Entities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Auth.Infrastructure.Hosting;

public sealed class AdministratorBootstrap(IServiceScopeFactory scopes, AdminOptions options) : IHostedService
{
    public async Task StartAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IAdministratorRepository>();
        if (await repository.ExistsAsync(ct))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(options.BootstrapUsername) || options.BootstrapUsername.Length > 100 || options.BootstrapPassword.Length is < 12 or > 128)
        {
            throw new InvalidOperationException("Configure initial administrator credentials externally before first startup.");
        }

        var passwords = scope.ServiceProvider.GetRequiredService<IAdminPasswords>();
        var cipher = scope.ServiceProvider.GetRequiredService<ISecretCipher>();
        var loginHash = cipher.LookupHash(options.BootstrapUsername.ToUpperInvariant(), "login");
        await repository.CreateInitialAsync(Administrator.Create(loginHash, await passwords.HashAsync(options.BootstrapPassword, ct), cipher.Encrypt(options.BootstrapUsername, "account:" + loginHash)), ct);
        options.BootstrapPassword = string.Empty;
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
