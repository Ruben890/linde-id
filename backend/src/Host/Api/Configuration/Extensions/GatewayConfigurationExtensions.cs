using LindeId.Api.Composition.Adapters;
using Documents.Application.Interfaces;
using Commons.Infrastructure.Persistence.Configuration;
using Microsoft.AspNetCore.RateLimiting;
using Commons.Infrastructure.Persistence.Transactions;
using ConnectorGateway.Application.Configuration;
using ConnectorGateway.Application.Interfaces;
using ConnectorGateway.Application.Services;
using ConnectorGateway.Application.Validation.Documents;
using ConnectorGateway.Infrastructure.Persistence.Contexts;
using ConnectorGateway.Infrastructure.Persistence.Repositories;
using ConnectorGateway.Infrastructure.Catalog.Services;
using ConnectorGateway.Infrastructure.Catalog.Hosting;
using ConnectorGateway.Infrastructure.Catalog.Models;
using ConnectorGateway.Domain.Enums;
using Documents.Infrastructure.Ocr.Catalog;
using ConnectorGateway.Presentation.Services;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;

namespace LindeId.Api.Configuration.Extensions;

public static class GatewayConfigurationExtensions
{
    public static void AddGateway(this WebApplicationBuilder builder)
    {
        var catalog = builder.Configuration.GetSection(CountryCatalogOptions.SectionName).Get<CountryCatalogOptions>() ?? new();
        if (!Uri.TryCreate(catalog.SourceRoot, UriKind.Absolute, out var source) ||
            source.Scheme != Uri.UriSchemeHttps || source.UserInfo.Length != 0 || source.Query.Length != 0 ||
            source.Fragment.Length != 0 || !source.AbsolutePath.EndsWith('/') ||
            string.IsNullOrWhiteSpace(catalog.CacheKey) || catalog.CacheKey.Length > 128 ||
            catalog.HttpTimeoutSeconds is < 1 or > 60 || catalog.ConnectionLifetimeSeconds is < 1 or > 3600 ||
            catalog.RefreshCheckSeconds is < 60 or > 86400 || catalog.LockSeconds is < 1 or > 600 ||
            catalog.LockSeconds <= catalog.HttpTimeoutSeconds * 2)
        {
            throw new InvalidOperationException("Invalid country catalog configuration.");
        }
        builder.Services.AddSingleton(catalog);
        var options = builder.Configuration.GetSection("Gateway").Get<GatewayOptions>() ?? new();
        if (options.LeaseSeconds is < 30 or > 300 || options.PollSeconds is < 1 or > 30)
        {
            throw new InvalidOperationException("Gateway requires Admin and valid lease/poll limits.");
        }

        var dispatch = builder.Configuration.GetSection("Gateway:DocumentEvents").Get<DocumentDispatchOptions>() ?? new();
        if (dispatch.Capacity is < 1 or > 256 || dispatch.Concurrency is < 1 or > 16 ||
            dispatch.WorkerKeySha256.Length > 0 && (dispatch.WorkerKeySha256.Length != 64 || !dispatch.WorkerKeySha256.All(Uri.IsHexDigit)))
        {
            throw new InvalidOperationException("Invalid document dispatch configuration.");
        }
        if (dispatch.ReceiptCapacity is < 1 or > 4096 || dispatch.ReceiptMinutes is < 1 or > 60 ||
            dispatch.IngressConcurrency is < 1 or > 64 || dispatch.IngressTimeoutSeconds is < 1 or > 30 ||
            dispatch.SubscriptionCapacity is < 1 or > 4096 || dispatch.OutcomeCapacity is < 1 or > 4096 ||
            dispatch.DeliveryConcurrency is < 1 or > 256 || dispatch.SubscriptionSeconds is < 30 or > 600 ||
            dispatch.OutcomeMinutes is < 1 or > 60 || dispatch.DeliveryTimeoutSeconds is < 1 or > 120 ||
            dispatch.AcknowledgementTimeoutSeconds is < 1 or > 30 || dispatch.AcknowledgementTimeoutSeconds > dispatch.DeliveryTimeoutSeconds ||
            dispatch.SubscriptionQueueCapacity is < 1 or > 256 || dispatch.RetryAttempts is < 1 or > 5 ||
            dispatch.RetryDelayMilliseconds is < 100 or > 10000 || dispatch.RetryMaximumDelayMilliseconds < dispatch.RetryDelayMilliseconds ||
            dispatch.RetryMaximumDelayMilliseconds > 30000 || dispatch.CircuitMinimumThroughput is < 2 or > 100 ||
            dispatch.CircuitSamplingSeconds is < 1 or > 300 || dispatch.CircuitBreakSeconds is < 1 or > 300 ||
            !double.IsFinite(dispatch.CircuitFailureRatio) || dispatch.CircuitFailureRatio is <= 0 or > 1)
        {
            throw new InvalidOperationException("Invalid document delivery limits.");
        }
        builder.Services.AddSingleton(dispatch);
        builder.Services.AddSingleton<IDocumentDispatchQueue, ConnectorGateway.Infrastructure.Delivery.Queues.DocumentDispatchQueue>();
        builder.Services.AddScoped<IObservationIngress, ConnectorGateway.Infrastructure.Delivery.Services.ObservationIngress>();
        builder.Services.AddScoped<FluentValidation.IValidator<Commons.Contracts.Connector.V1.DocumentScanned>, DocumentObservationValidator>();
        builder.Services.AddHostedService<ConnectorGateway.Infrastructure.Delivery.Hosting.DocumentDispatchWorker>();
        builder.Services.AddRateLimiter(limits => limits.AddConcurrencyLimiter("document-workers", limiter =>
        {
            limiter.PermitLimit = dispatch.IngressConcurrency;
            limiter.QueueLimit = 0;
        }));

        builder.Services.AddSingleton(options);
        builder.Services.AddDbContext<GatewayDbContext>(db => db.UseNpgsql(DatabaseConnection.Read(builder.Configuration)));
        builder.Services.AddScoped<EfUnitOfWork<GatewayDbContext>>();
        builder.Services.AddScoped<IConnectorStore, ConnectorStore>();
        builder.Services.AddScoped<IDocumentObservationQueries, DocumentObservationQueries>();
        builder.Services.AddScoped<IDocumentTagCatalog, DocumentTagCatalog>();
        builder.Services.AddScoped<IAdminDocumentCatalog, AdminDocumentCatalog>();
        builder.Services.AddScoped<IAppDocumentPolicyStore, AppDocumentPolicyStore>();
        builder.Services.AddScoped<IDocumentAcceptancePolicy, GatewayDocumentAcceptancePolicy>();
        foreach (var profile in DocumentLayoutProfileCatalog.Discover())
        {
            var kind = profile.Kind switch
            {
                Documents.Domain.Enums.DocumentKind.NationalId => CatalogDocumentKind.NationalId,
                Documents.Domain.Enums.DocumentKind.Passport => CatalogDocumentKind.Passport,
                _ => throw new InvalidOperationException("Unsupported catalog document kind.")
            };
            builder.Services.AddSingleton(new DocumentTagSeed(profile.Front, profile.Country, kind,
                CatalogDocumentSide.Front, profile.Profile, profile.Name, profile.Edition));
            if (profile.Back is { } back)
            {
                builder.Services.AddSingleton(new DocumentTagSeed(back, profile.Country, kind,
                    CatalogDocumentSide.Back, profile.Profile, profile.Name, profile.Edition));
            }
        }
        builder.Services.AddHostedService<DocumentCatalogInitializer>();
        builder.Services.AddScoped<FluentValidation.IValidator<string[]>, DocumentTagRequestValidator>();
        builder.Services.AddScoped<DocumentTagCatalogService>();
        builder.Services.AddScoped<GatewayExchange>();
        builder.Services.AddSingleton<IDocumentObservationDelivery, ConnectorGateway.Infrastructure.Delivery.Services.DocumentObservationDelivery>();
        builder.Services.AddScoped<IConnectorAdministration, ConnectorAdministration>();
        builder.Services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(options.Redis));
        builder.Services.AddHttpClient(nameof(RedisCountryCatalog), client => client.Timeout = TimeSpan.FromSeconds(catalog.HttpTimeoutSeconds))
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                UseCookies = false,
                PooledConnectionLifetime = TimeSpan.FromSeconds(catalog.ConnectionLifetimeSeconds),
                AllowAutoRedirect = false
            })
            .RemoveAllLoggers();
        builder.Services.AddSingleton<ICountryCatalog, RedisCountryCatalog>();
        builder.Services.AddHostedService<CatalogRefreshWorker>();
        builder.Services.AddGrpc(options =>
        {
            options.MaxReceiveMessageSize = 65536;
            options.MaxSendMessageSize = 65536;
            options.EnableDetailedErrors = false;
        });
    }
}
