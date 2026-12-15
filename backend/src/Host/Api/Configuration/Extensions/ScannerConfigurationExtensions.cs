using LindeId.Api.Endpoints.Scanner;
using Auth.Presentation.Security.Scanner;
using FluentValidation;
using Microsoft.AspNetCore.Authentication;
using Verification.Application.Configuration;
using Verification.Application.DTOs.Scanner;
using Verification.Application.Interfaces.Scanner;
using Verification.Application.Services.Scanner;
using Verification.Application.Validation.Scanner;
using Verification.Infrastructure.Persistence.Repositories;
using Verification.Infrastructure.Security.Scanner;
using Commons.Infrastructure.Security.Configuration;

namespace LindeId.Api.Configuration.Extensions;

public static class ScannerConfigurationExtensions
{
    public static void AddScanner(this IServiceCollection services, IConfiguration configuration)
    {
        var key = configuration["Scanner:SigningKey"] ?? string.Empty;
        if (key.Length != 64 || !key.All(char.IsAsciiHexDigit))
        {
            throw new InvalidOperationException("Scanner:SigningKey requires 32 externally supplied random bytes encoded as hex.");
        }
        var policy = configuration.GetSection("Scanner:Policy").Get<ScannerPolicy>() ?? new ScannerPolicy();
        if (policy.TokenMinutes is < 1 or > 30 || policy.PairingMinutes is < 1 or > 30)
        {
            throw new InvalidOperationException("Invalid scanner lifetime policy.");
        }
        services.AddSingleton(policy);
        services.AddSecretCipher(configuration);
        services.AddSingleton<IScannerSecret>(new ScannerSecret(Convert.FromHexString(key)));
        services.AddScoped<IScannerGrantRepository, ScannerGrantRepository>();
        services.AddScoped<IScannerParentAccess, ScannerParentAccess>();
        services.AddScoped<ScannerGrantService>();
        services.AddScoped<ScannerDocumentSelectionService>();
        services.AddScoped<IValidator<SelectScannerDocument>, SelectScannerDocumentValidator>();
        services.AddScoped<IValidator<IssueScannerGrant>, IssueScannerGrantValidator>();
        services.AddAuthentication().AddScheme<AuthenticationSchemeOptions, ScannerAuthenticationHandler>(ScannerProtocol.Scheme, _ => { });
        services.AddAuthorization(options => options.AddPolicy(ScannerProtocol.Policy, policy =>
            policy.AddAuthenticationSchemes(ScannerProtocol.Scheme).RequireAuthenticatedUser()));
        var origins = configuration.GetSection("Scanner:AllowedOrigins").Get<string[]>() ?? [];
        if (origins.Any(origin => !Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
            (uri.Scheme != "https" && !(uri.Scheme == "http" && uri.IsLoopback)) || uri.GetLeftPart(UriPartial.Authority) != origin))
        {
            throw new InvalidOperationException("Scanner origins must be explicit HTTPS origins or local loopback.");
        }
        services.AddCors(options => options.AddPolicy(ScannerProtocol.Policy, builder =>
            builder.WithOrigins(origins).WithMethods("GET", "POST").WithHeaders("Authorization", "Content-Type", "Idempotency-Key", "If-Match", "Last-Event-ID", "X-Correlation-ID", ScannerDeviceDiagnostics.Header)
                .WithExposedHeaders("ETag", "X-Correlation-ID")));
    }
}
