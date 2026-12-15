using Administration.Application.Interfaces.Workspace;
using Administration.Application.DTOs.Workspace;
using Administration.Application.Validation.Workspace;
using Administration.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Commons.Infrastructure.Persistence.Configuration;
using Auth.Application.Services;
using Auth.Application.Interfaces.Services;
using Auth.Application.Interfaces.Repositories;
using System.Threading.RateLimiting;
using Auth.Application.Configuration;
using Auth.Application.DTOs.Authentication;
using Administration.Application.DTOs.Commands;
using Administration.Application.Interfaces.Repositories;
using Auth.Application.Interfaces.Security;
using Administration.Application.Services;
using Auth.Application.Validation.Authentication;
using Administration.Application.Validation.Companies;
using Administration.Infrastructure.Persistence.Contexts;
using Administration.Infrastructure.Persistence.Repositories;
using Auth.Presentation.Security;
using Auth.Infrastructure.Hosting;
using Auth.Infrastructure.Persistence.Contexts;
using Auth.Infrastructure.Persistence.Repositories;
using Auth.Infrastructure.Recovery;
using Auth.Infrastructure.Security;
using Commons.Infrastructure.Persistence.Transactions;
using Commons.Infrastructure.Security.Configuration;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Company.Application.Configuration;
using Company.Domain.Enums;

namespace LindeId.Api.Configuration.Extensions;

public static class AdministrationConfigurationExtensions
{
    public static void AddAdministration(this WebApplicationBuilder builder)
    {
        var options = builder.Configuration.GetSection("Admin").Get<AdminOptions>() ?? new();
        var environmentName = builder.Configuration["Deployment:Environment"] ?? "Development";
        if (!builder.Environment.IsDevelopment() && builder.Configuration["Deployment:Environment"] is null)
        {
            throw new InvalidOperationException("Configure Deployment:Environment explicitly outside Development.");
        }

        if (!Enum.TryParse<DeploymentEnvironment>(environmentName, out var environment) || !Enum.IsDefined(environment))
        {
            throw new InvalidOperationException("Invalid deployment environment.");
        }

        builder.Services.AddSingleton(new CredentialEnvironment(environment));
        builder.Services.AddSingleton(options);
        if (options.CompanyName?.Trim() is not { Length: >= 1 and <= 150 } || options.SessionMinutes is < 1 or > 120 || options.LoginPermitLimit is < 1 or > 100 ||
            options.RecoveryPermitLimit is < 1 or > 20 || options.RateLimitWindowSeconds is < 1 or > 3600)
        {
            throw new InvalidOperationException("Admin requires Sessions and a valid session duration.");
        }

        if (options.CompanyAddress is not { Length: <= 500 } ||
            options.CompanyWebsite is not { Length: <= 2048 } ||
            (options.CompanyWebsite.Length > 0 &&
                (!Uri.TryCreate(options.CompanyWebsite, UriKind.Absolute, out var website) ||
                    (website.Scheme != Uri.UriSchemeHttp && website.Scheme != Uri.UriSchemeHttps) ||
                    string.IsNullOrEmpty(website.Host))))
        {
            throw new InvalidOperationException("Configure a valid installation address and HTTP(S) website.");
        }

        builder.Services.AddSecretCipher(builder.Configuration);
        builder.Services.AddSingleton<IAdminPasswords, AdminPasswords>();
        var recovery = builder.Configuration.GetSection("Admin:Recovery").Get<RecoveryOptions>() ?? new();
        if (recovery.OperationsKeySha256.Length > 0 &&
            (recovery.OperationsKeySha256.Length != 64 || !recovery.OperationsKeySha256.All(Uri.IsHexDigit)))
        {
            throw new InvalidOperationException("Configure a valid operations key SHA256.");
        }
        builder.Services.AddSingleton(recovery);
        builder.Services.AddScoped<IAdministratorRecovery, AdministratorRecovery>();
        builder.Services.AddScoped<IValidator<RecoveryRequest>, RecoveryValidator>();
        builder.Services.AddDbContext<AdministrationDbContext>(db => db.UseNpgsql(DatabaseConnection.Read(builder.Configuration)));
        builder.Services.AddScoped<EfUnitOfWork<AdministrationDbContext>>();
        builder.Services.AddDbContext<AuthDbContext>(db => db.UseNpgsql(DatabaseConnection.Read(builder.Configuration)));
        builder.Services.AddScoped<IAdministratorRepository, AdministratorRepository>();
        builder.Services.AddScoped<IAdminData, AdminData>();
        builder.Services.AddScoped<IWorkspaceAccess, WorkspaceAccess>();
        builder.Services.AddScoped<IWorkspaceRoleCommands, WorkspaceRoleCommands>();
        builder.Services.AddScoped<IWorkspaceUserCommands, WorkspaceUserCommands>();
        builder.Services.AddScoped<IWorkspaceGrantCommands, WorkspaceGrantCommands>();
        builder.Services.AddScoped<IWorkspaceMembershipCatalog, WorkspaceMembershipQueries>();
        builder.Services.AddScoped<IWorkspaceEnvironmentCommands, WorkspaceEnvironmentCommands>();
        builder.Services.AddScoped<IWorkspaceVariables, WorkspaceVariables>();
        builder.Services.AddScoped<IValidator<WorkspaceRoleRequest>, WorkspaceRoleValidator>();
        builder.Services.AddScoped<IValidator<WorkspaceUserRequest>, WorkspaceUserValidator>();
        builder.Services.AddScoped<IValidator<WorkspaceVariableRequest>, WorkspaceVariableValidator>();
        builder.Services.AddScoped<IValidator<WorkspaceVariableReveal>, WorkspaceVariableRevealValidator>();
        builder.Services.AddScoped<Auth.Application.Interfaces.Credentials.ICredentialAccess>(services => services.GetRequiredService<IAdminData>());
        builder.Services.AddScoped<AdministratorAuthentication>();
        builder.Services.AddScoped<TenantManagement>();
        builder.Services.AddScoped<IValidator<LoginRequest>, LoginValidator>();
        builder.Services.AddScoped<IValidator<PasswordChangeRequest>, PasswordChangeValidator>();
        builder.Services.AddScoped<IValidator<AdminCommand>, AdminCommandValidator>();
        builder.Services.AddHostedService<AdministratorBootstrap>();
        builder.Services.AddScoped<AdminCookieEvents>();
        var authentication = builder.Services.AddAuthentication();
        authentication.AddIdentityCookies(identity =>
        {
            identity.ApplicationCookie!.Configure(cookie => ConfigurePortalCookie(cookie, "PlatformAdmin", true));
        });
        authentication.AddCookie(AdminProtocol.CompanyScheme, cookie =>
            ConfigurePortalCookie(cookie, AdminProtocol.CompanyScheme, false));

        void ConfigurePortalCookie(Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions cookie,
            string name, bool sliding)
        {
            cookie.Cookie.Name = name;
            cookie.Cookie.HttpOnly = true;
            cookie.Cookie.SameSite = SameSiteMode.Strict;
            cookie.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
                ? CookieSecurePolicy.SameAsRequest
                : CookieSecurePolicy.Always;
            cookie.SlidingExpiration = sliding;
            cookie.ExpireTimeSpan = TimeSpan.FromMinutes(options.SessionMinutes);
            cookie.EventsType = typeof(AdminCookieEvents);
        }

        builder.Services.AddAuthorization(auth =>
        {
            auth.AddPolicy(AdminProtocol.Scheme, policy => policy.AddAuthenticationSchemes(AdminProtocol.Scheme).RequireAuthenticatedUser());
            auth.AddPolicy(AdminProtocol.AdministratorPolicy, policy => policy.AddAuthenticationSchemes(AdminProtocol.Scheme).RequireRole(AdminProtocol.AdministratorRole));
            auth.AddPolicy(AdminProtocol.ReaderPolicy, policy => policy.AddAuthenticationSchemes(AdminProtocol.CompanyScheme).RequireRole(AdminProtocol.ReaderRole));
        });
        builder.Services.AddAntiforgery(csrf =>
        {
            csrf.HeaderName = "X-CSRF-Token";
            csrf.Cookie.Name = "PlatformCsrf";
            csrf.Cookie.SameSite = SameSiteMode.Strict;
            csrf.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        });
        builder.Services.AddRateLimiter(limits => limits.AddPolicy("AdminRecovery", _ => RateLimitPartition.GetFixedWindowLimiter("recovery", _ => new FixedWindowRateLimiterOptions { PermitLimit = options.RecoveryPermitLimit, Window = TimeSpan.FromSeconds(options.RateLimitWindowSeconds), QueueLimit = 0 })));
        builder.Services.AddRateLimiter(limits => limits.AddPolicy("AdminLogin", context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions { PermitLimit = options.LoginPermitLimit, Window = TimeSpan.FromSeconds(options.RateLimitWindowSeconds), QueueLimit = 0 })));
    }
}
