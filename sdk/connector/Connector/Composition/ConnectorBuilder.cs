using Commons.Contracts.Connector.V1;
using LindeId.Connector.Abstractions;
using LindeId.Connector.Configuration;
using LindeId.Connector.Errors;
using LindeId.Connector.Documents.Policies.Configuration;
using LindeId.Connector.Documents.Policies.Hosting;
using LindeId.Connector.Documents.Policies.Services;
using LindeId.Connector.Documents.ValueObjects;
using LindeId.Connector.Processing;
using Microsoft.Extensions.DependencyInjection;

namespace LindeId.Connector.Composition;

/// <summary>Configura adaptadores y políticas del conector mediante inyección de dependencias.</summary>
public sealed class ConnectorBuilder(IServiceCollection services)
{
    /// <summary>Añade el módulo HTTP optativo sin modificar el Observer ni las validaciones centrales.</summary>
    /// <typeparam name="THooks">Extensión empresarial que comprueba acceso a sus sesiones.</typeparam>
    /// <param name="configure">Configuración de rutas y API key. Los documentos permitidos se definen en el panel Admin.</param>
    /// <returns>Este Builder para continuar registrando adaptadores.</returns>
    public ConnectorBuilder AddScannerHttp<THooks>(Action<LindeId.Connector.Scanner.Configuration.ScannerHttpOptions> configure)
        where THooks : LindeId.Connector.Scanner.Interfaces.LindeIdScannerHooks
    {
        LindeId.Connector.Scanner.Composition.ScannerHttpRegistration.AddLindeIdScannerHttp<THooks>(services, configure);
        return this;
    }

    /// <summary>Registra un observador con ámbito de DI que recibe documentos tipados transitorios.</summary>
    public ConnectorBuilder AddDocumentObserver<TObserver>() where TObserver : class, IDocumentScannedObserver
    {
        services.Configure<DocumentObservationOptions>(options => options.Enabled = true);
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddEnumerable(services,
            ServiceDescriptor.Singleton<Microsoft.Extensions.Hosting.IHostedService, LindeId.Connector.Documents.Hosting.DocumentObservationWorker>());
        services.AddScoped<IDocumentScannedObserver, TObserver>();
        return this;
    }

    /// <summary>Registra el adaptador y mapper de la fuente de la empresa; TResponse no sale de su ACL.</summary>
    public ConnectorBuilder AddDocumentIssuer<TResponse, TAdapter, TMapper>()
        where TAdapter : class, LindeId.Connector.Documents.Interfaces.IDocumentIssuerAdapter<TResponse>
        where TMapper : class, LindeId.Connector.Documents.Interfaces.IDocumentIssuerMapper<TResponse>
    {
        if (services.Any(descriptor => descriptor.ServiceType == typeof(LindeId.Connector.Documents.Interfaces.IDocumentIssuerBinding)))
        {
            throw new ConnectorConfigurationException("Only one document issuer binding is allowed; route by document type inside the adapter.");
        }
        services.AddSingleton<TAdapter>();
        services.AddSingleton<TMapper>();
        services.AddSingleton<LindeId.Connector.Documents.Interfaces.IDocumentIssuerBinding>(provider =>
            new LindeId.Connector.Documents.Services.DocumentIssuerBinding<TResponse>(provider.GetRequiredService<TAdapter>(), provider.GetRequiredService<TMapper>()));
        return this;
    }

    /// <summary>Registra el observador que recibe el resultado operativo de comparación.</summary>
    public ConnectorBuilder AddDocumentVerificationObserver<TObserver>()
        where TObserver : class, LindeId.Connector.Documents.Interfaces.IDocumentVerificationObserver
    {
        services.AddScoped<LindeId.Connector.Documents.Interfaces.IDocumentVerificationObserver, TObserver>();
        return this;
    }

    /// <summary>Configura tipos, tags y fechas aceptados; valida tags contra el catálogo antes del arranque.</summary>
    public ConnectorBuilder AcceptDocuments(IReadOnlyCollection<string> allowedTags,
        Action<DocumentAcceptanceOptions>? configure = null)
    {
        if (allowedTags is null || allowedTags.Count is < 1 or > 64)
        {
            throw new ConnectorConfigurationException("Configure between 1 and 64 supported document tags.");
        }
        var tags = new HashSet<DocumentTagId>();
        foreach (var value in allowedTags)
        {
            DocumentTagId tag;
            try
            {
                tag = new DocumentTagId(value);
            }
            catch (ArgumentException)
            {
                throw new ConnectorConfigurationException("Invalid document tag identifier.");
            }
            if (!tags.Add(tag))
            {
                throw new ConnectorConfigurationException("Document tags must not be repeated.");
            }
        }
        return AcceptDocuments(options =>
        {
            configure?.Invoke(options);
            if (options.AllowedTags is null || options.AllowedTags.Count > 0)
            {
                throw new ConnectorConfigurationException("Configure document tags in one place.");
            }
            options.AllowedTags = tags;
        });
    }

    /// <summary>Configura tipos, tags y fechas aceptados; valida tags contra el catálogo antes del arranque.</summary>
    public ConnectorBuilder AcceptDocuments(Action<DocumentAcceptanceOptions> configure)
    {
        EnsureNoDocumentPolicy();
        if (configure is null)
        {
            throw new ConnectorConfigurationException("Document policy configuration is required.");
        }
        var options = new DocumentAcceptanceOptions();
        try
        {
            configure(options);
            // Validate and copy the policy before registering any services.
            var policy = new ConfiguredDocumentAcceptancePolicy(options, TimeProvider.System);
            if (options.AllowedTags.Count > 0)
            {
                var selection = new DocumentTagSelection(options);
                policy = new ConfiguredDocumentAcceptancePolicy(options, TimeProvider.System, selection);
                services.AddSingleton(selection);
                services.AddSingleton<Scanner.Interfaces.IScannerDocumentCatalog>(selection);
                services.AddHostedService<DocumentTagStartup>();
            }
            services.AddSingleton<IDocumentAcceptancePolicy>(policy);
        }
        catch (ArgumentException)
        {
            throw new ConnectorConfigurationException("Invalid document acceptance policy.");
        }
        return this;
    }

    /// <summary>Registra una única política empresarial; no sustituye controles documentales del servidor.</summary>
    public ConnectorBuilder AddDocumentPolicy<TPolicy>() where TPolicy : class, IDocumentAcceptancePolicy
    {
        EnsureNoDocumentPolicy();
        services.AddScoped<IDocumentAcceptancePolicy, TPolicy>();
        return this;
    }

    private void EnsureNoDocumentPolicy()
    {
        if (services.Any(descriptor => descriptor.ServiceType == typeof(IDocumentAcceptancePolicy)))
        {
            throw new ConnectorConfigurationException("Only one document acceptance policy is allowed.");
        }
    }

    /// <summary>Registra capacidades, país y adaptador del emisor. Solo declara idempotencia si el emisor la garantiza.</summary>
    public ConnectorBuilder AddProvider<TResponse, TAdapter, TMapper>(string country, DocumentType document, IEnumerable<ValidationCapability> checks, bool idempotentQueries = false)
        where TAdapter : class, IProviderAdapter<TResponse> where TMapper : class, IResultMapper<TResponse>
    {
        var capability = new ConnectorCapability
        {
            IssuingCountryAlpha3 = country.ToUpperInvariant(),
            DocumentType = document,
            IdempotentQueries = idempotentQueries
        };
        capability.Checks.AddRange(checks);
        if (capability.IssuingCountryAlpha3.Length is < 2 or > 3 || !capability.IssuingCountryAlpha3.All(char.IsAsciiLetterUpper) || document == DocumentType.Unspecified || !Enum.IsDefined(document) || capability.Checks.Count is < 1 or > 5 || capability.Checks.Distinct().Count() != capability.Checks.Count || capability.Checks.Any(value => value == ValidationCapability.Unspecified || !Enum.IsDefined(value)))
        {
            throw new ConnectorConfigurationException("Invalid provider capability.");
        }

        services.AddSingleton<TAdapter>();
        services.AddSingleton<TMapper>();
        services.AddSingleton<IProviderBinding>(provider => new ProviderBinding<TResponse>(provider.GetRequiredService<TAdapter>(), provider.GetRequiredService<TMapper>(), capability));
        return this;
    }
}
