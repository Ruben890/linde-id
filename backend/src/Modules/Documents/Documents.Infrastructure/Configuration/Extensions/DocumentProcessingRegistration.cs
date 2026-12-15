using Commons.Infrastructure.Persistence.Configuration;
using Commons.Infrastructure.Storage;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Commons.Infrastructure.Messaging.Kafka.Configuration;
using Commons.Infrastructure.Messaging.Persistence.Services;
using Commons.Infrastructure.Persistence.Transactions;
using Commons.Infrastructure.Persistence.Locking;
using Documents.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Documents.Infrastructure.Messaging.Handlers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Documents.Application.Interfaces;
using Documents.Application.Services;
using Documents.Infrastructure.Configuration.Options;
using Documents.Infrastructure.Hosting;
using Documents.Infrastructure.Storage;
using Documents.Infrastructure.Transport;
using Documents.Infrastructure.Persistence.Repositories;
using Commons.Infrastructure.Security.Configuration;

namespace Documents.Infrastructure.Configuration.Extensions;

public static class DocumentProcessingRegistration
{
    public static IServiceCollection AddDocumentValidation(this IServiceCollection services, IConfiguration configuration) =>
        services.AddDocumentProcessing(configuration, extract: false);

    public static IServiceCollection AddDocumentExtraction(this IServiceCollection services, IConfiguration configuration) =>
        services.AddDocumentProcessing(configuration, extract: true);

    private static IServiceCollection AddDocumentProcessing(this IServiceCollection services, IConfiguration configuration, bool extract)
    {
        var options = configuration.GetSection(DocumentProcessingOptions.SectionName).Get<DocumentProcessingOptions>() ?? new();
        if (string.IsNullOrWhiteSpace(options.ValidationConsumerGroup))
        {
            throw new InvalidOperationException("Document validation consumer group is required.");
        }
        services.TryAddSingleton(options);
        var dependencies = configuration.GetSection("Captures").Get<DocumentStorageOptions>() ?? new();
        services.AddDbContext<DocumentDbContext>(database => database.UseNpgsql(DatabaseConnection.Read(configuration)));
        services.AddScoped<EfUnitOfWork<DocumentDbContext>>();
        services.AddScoped<PostgresAdvisoryLock<DocumentDbContext>>();
        services.AddScoped<RejectedEventStore<DocumentDbContext>>();
        services.AddKafkaMessaging(dependencies.KafkaBootstrapServers);
        services.TryAddSingleton(dependencies);
        services.AddScoped<IDocumentProcessingRepository, DocumentProcessingRepository>();
        if (!extract)
        {
            services.AddScoped<DocumentValidationEventHandler>();
            services.AddHostedService<DocumentValidationWorker>();
            return services;
        }
        if (string.IsNullOrWhiteSpace(options.ConsumerGroup) || string.IsNullOrWhiteSpace(options.ValidationConsumerGroup) ||
            options.GatewayRequestTimeoutSeconds is < 1 or > 60 ||
            options.ObservationTimeoutSeconds is < 1 or > 120 || options.ObservationPollMilliseconds is < 100 or > 10000 ||
            options.ObservationRetryAttempts is < 1 or > 5 || options.ObservationRetryDelayMilliseconds is < 100 or > 10000 ||
            options.ProcessingLeaseSeconds is < 30 or > 600 ||
            options.ProcessingLeaseSeconds <= options.OcrTimeoutSeconds + options.ObservationTimeoutSeconds ||
            options.GatewayRequestTimeoutSeconds > options.ObservationTimeoutSeconds)
        {
            throw new InvalidOperationException("Document consumer groups are required.");
        }
        if (options.OcrTimeoutSeconds is < 1 or > 30 || options.MaximumImageBytes is < 1 or > 10485760)
        {
            throw new InvalidOperationException("Document processing configuration is invalid.");
        }
        if (dependencies.StorageNetworkTimeoutSeconds is < 1 or > 60 || dependencies.StorageRetryAttempts is < 0 or > 5)
        {
            throw new InvalidOperationException("Invalid document storage retry configuration.");
        }
        services.AddCaptureObjectStorage(configuration, dependencies.LocalEmulator, dependencies.EmulatorHost,
            dependencies.StorageNetworkTimeoutSeconds, dependencies.StorageRetryAttempts);
        services.AddDocumentOcr(options);
        services.AddSecretCipher(configuration);
        services.AddScoped<IDocumentImageReader, SnapshotImageReader>();
        services.AddScoped<DocumentExtractionService>();
        services.AddScoped<DocumentExtractionEventHandler>();
        services.AddScoped<IDocumentObservationPublisher, GatewayObservationPublisher>();
        services.AddHostedService<DocumentExtractionWorker>();
        return services;
    }
}
