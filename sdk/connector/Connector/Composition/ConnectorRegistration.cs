using Microsoft.Extensions.Configuration;
using System.Net.Http.Headers;
using LindeId.Connector.Transport;
using LindeId.Connector.Abstractions;
using LindeId.Connector.Configuration;
using LindeId.Connector.Errors;
using LindeId.Connector.Hosting;
using LindeId.Connector.Monitoring;
using Microsoft.Extensions.DependencyInjection;

namespace LindeId.Connector.Composition;

/// <summary>Registro del SDK con configuración pública del paquete y secretos externos.</summary>
public static class ConnectorRegistration
{
    /// <summary>Registra el conector; valida ConnectorOptions antes de crear conexiones y devuelve el Builder.</summary>
    public static ConnectorBuilder AddLindeIdConnector(this IServiceCollection services, IConfiguration configuration) =>
        services.AddLindeIdConnector(options => configuration.GetSection("Connector").Bind(options));

    /// <summary>Registra el conector; valida ConnectorOptions antes de crear conexiones y devuelve el Builder.</summary>
    public static ConnectorBuilder AddLindeIdConnector(this IServiceCollection services, Action<ConnectorOptions> configure)
    {
        var options = ConnectorPackageDefaults.CreateOptions();
        configure(options);
        if (options.Gateway is not { IsAbsoluteUri: true })
        {
            throw new ConnectorConfigurationException("Connector:Gateway is required and must be an absolute URL.");
        }

        if (options.ConnectorId == Guid.Empty || options.Token.Length != 97 ||
            options.Gateway.UserInfo.Length != 0 ||
            options.Gateway.Query.Length != 0 || options.Gateway.Fragment.Length != 0 ||
            options.Gateway.Scheme != Uri.UriSchemeHttps &&
                !(options.AllowLoopbackHttp && options.Gateway.IsLoopback && options.Gateway.Scheme == Uri.UriSchemeHttp) ||
            !System.Text.RegularExpressions.Regex.IsMatch(options.ApiVersion, "^v[1-9][0-9]{0,8}$") ||
            options.QueryTimeoutSeconds is < 1 or > 20 || !Enum.IsDefined(options.Transport) ||
            options.ExchangeTimeoutSeconds is < 31 or > 120 || options.CountriesTimeoutSeconds is < 1 or > 60 ||
            options.ConnectionLifetimeSeconds is < 1 or > 3600 ||
            options.DocumentTagsTimeoutSeconds is < 1 or > 60 || options.DocumentTagsRetrySeconds is < 1 or > 60)
        {
            throw new ConnectorConfigurationException("Invalid connector configuration.");
        }

        services.AddHttpClient(ConnectorHttpClients.Exchange, client =>
        {
            client.BaseAddress = options.Gateway;
            client.Timeout = TimeSpan.FromSeconds(options.ExchangeTimeoutSeconds);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.Token);
        }).ConfigurePrimaryHttpMessageHandler(() => CreateHandler(options)).RemoveAllLoggers();
        services.AddHttpClient(ConnectorHttpClients.Countries, client =>
        {
            client.BaseAddress = options.Gateway;
            client.Timeout = TimeSpan.FromSeconds(options.CountriesTimeoutSeconds);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.Token);
            if (options.Transport == TransportKind.Grpc)
            {
                client.DefaultRequestVersion = System.Net.HttpVersion.Version20;
                client.DefaultVersionPolicy = HttpVersionPolicy.RequestVersionExact;
            }
        }).ConfigurePrimaryHttpMessageHandler(() => CreateHandler(options)).RemoveAllLoggers();
        services.AddHttpClient(ConnectorHttpClients.DocumentTags, client =>
        {
            client.BaseAddress = options.Gateway;
            client.Timeout = TimeSpan.FromSeconds(options.DocumentTagsTimeoutSeconds);
            client.MaxResponseContentBufferSize = 65536;
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.Token);
            if (options.Transport == TransportKind.Grpc)
            {
                client.DefaultRequestVersion = System.Net.HttpVersion.Version20;
                client.DefaultVersionPolicy = HttpVersionPolicy.RequestVersionExact;
            }
        }).ConfigurePrimaryHttpMessageHandler(() => CreateHandler(options)).RemoveAllLoggers();
        services.AddOptions<DocumentObservationOptions>().Validate(value => value.TimeoutSeconds is >= 1 and <= 5, "Document callback timeout must be 1–5 seconds.").ValidateOnStart();
        services.AddSingleton(options);
        services.AddSingleton<ConnectorMonitor>();
        services.AddSingleton<IConnectorMonitor>(provider => provider.GetRequiredService<ConnectorMonitor>());
        services.AddSingleton<LindeId.Connector.Documents.Queues.DocumentObservationQueue>();
        services.AddHostedService<ConnectorWorker>();
        services.AddHealthChecks().AddCheck<LindeId.Connector.Health.ConnectorHealthCheck>("enterprise-connector");
        return new ConnectorBuilder(services);
    }

    private static SocketsHttpHandler CreateHandler(ConnectorOptions options) => new()
    {
        UseCookies = false,
        AllowAutoRedirect = false,
        PooledConnectionLifetime = TimeSpan.FromSeconds(options.ConnectionLifetimeSeconds)
    };
}
