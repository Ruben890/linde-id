using LindeId.Connector.Errors;
using LindeId.Connector.Scanner.Configuration;
using LindeId.Connector.Scanner.Interfaces;
using LindeId.Connector.Scanner.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Text.RegularExpressions;
using System.Threading.RateLimiting;

namespace LindeId.Connector.Scanner.Composition;

/// <summary>Registra el módulo HTTP optativo. No inicia ni modifica el Observer saliente.</summary>
public static class ScannerHttpRegistration
{
    /// <summary>Lee ScannerHttp de appsettings/entorno y registra hooks de empresa con ámbito de petición.</summary>
    public static IServiceCollection AddLindeIdScannerHttp<THooks>(this IServiceCollection services, IConfiguration configuration)
        where THooks : LindeIdScannerHooks => services.AddLindeIdScannerHttp<THooks>(options => configuration.GetSection("ScannerHttp").Bind(options));

    /// <summary>Configura rutas, tipos y acceso. Rechaza configuraciones inválidas antes de arrancar el host.</summary>
    public static IServiceCollection AddLindeIdScannerHttp<THooks>(this IServiceCollection services, Action<ScannerHttpOptions> configure)
        where THooks : LindeIdScannerHooks
    {
        var options = new ScannerHttpOptions();
        configure(options);
        options = options.Snapshot();
        if (options.Gateway is not { IsAbsoluteUri: true })
        {
            throw new ConnectorConfigurationException("ScannerHttp:Gateway is required and must be an absolute URL.");
        }

        if (services.Any(service => service.ServiceType == typeof(ScannerHttpOptions)) ||
            options.Gateway.UserInfo.Length != 0 ||
            options.Gateway.Query.Length != 0 || options.Gateway.Fragment.Length != 0 ||
            options.Gateway.Scheme != Uri.UriSchemeHttps && !(options.AllowLoopbackHttp && options.Gateway.IsLoopback && options.Gateway.Scheme == Uri.UriSchemeHttp) ||
            !Regex.IsMatch(options.ApiVersion, "^v[1-9][0-9]{0,8}$") ||
            !Regex.IsMatch(options.RoutePrefix, "^(/[a-zA-Z0-9_-]+){1,6}$") ||
            string.IsNullOrEmpty(options.ApiKey) || options.ApiKey.Length is < 32 or > 256 || options.ApiKey.Any(character => !char.IsAsciiLetterOrDigit(character) && character is not '-' and not '_' and not '.') ||
            string.IsNullOrWhiteSpace(options.AuthorizationPolicy) ||
            options.RequestTimeoutSeconds is < 1 or > 60 || options.EventsTimeoutSeconds is < 40 or > 120 || options.MaximumConcurrency is < 1 or > 256 || options.ConnectionLifetimeSeconds is < 1 or > 3600)
        {
            throw new ConnectorConfigurationException("Invalid ScannerHttp configuration.");
        }
        services.AddAntiforgery(configuration => configuration.HeaderName = "X-CSRF-TOKEN");
        services.AddSingleton(options);
        services.AddKeyedSingleton<ConcurrencyLimiter>(ScannerRoutes.ClientName, (_, _) =>
            new ConcurrencyLimiter(new ConcurrencyLimiterOptions { PermitLimit = options.MaximumConcurrency, QueueLimit = 0 }));
        services.AddScoped<LindeIdScannerHooks, THooks>();
        services.AddScoped<ILindeIdScannerService, LindeIdScannerService>();
        services.AddHttpClient(ScannerRoutes.ClientName, client =>
        {
            client.BaseAddress = new Uri(options.Gateway.AbsoluteUri.TrimEnd('/') + "/");
            client.Timeout = Timeout.InfiniteTimeSpan;
            client.MaxResponseContentBufferSize = 65536;
        }).ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            PooledConnectionLifetime = TimeSpan.FromSeconds(options.ConnectionLifetimeSeconds)
        }).RemoveAllLoggers();
        return services;
    }
}
