using Commons.Infrastructure.Persistence.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Commons.Contracts.Documents.Interfaces;
using Commons.Infrastructure.Storage;
using Verification.Infrastructure.Storage;
using Commons.Infrastructure.Messaging.Kafka.Configuration;
using Verification.Infrastructure.Messaging.Handlers;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Verification.Application.Configuration.Options;
using Verification.Application.Interfaces.Events;
using Verification.Application.Interfaces.Persistence;
using Verification.Application.Interfaces.Repositories;
using Verification.Application.Interfaces.Storage;
using Verification.Application.Interfaces.Scanner;
using Verification.Application.Services.Captures;
using Verification.Application.Validation.Captures;
using Verification.Infrastructure.Configuration.Options;
using Verification.Infrastructure.Messaging.Services;
using Verification.Infrastructure.Persistence.Contexts;
using Verification.Infrastructure.Persistence.Repositories;
using Verification.Infrastructure.Persistence.Transactions;
using Commons.Infrastructure.Security.Configuration;
using Verification.Application.Services.Scanner;
using Verification.Application.DTOs.Scanner;
using Verification.Application.Validation.Scanner;
using Verification.Infrastructure.Storage.Quality;
using Verification.Infrastructure.Messaging.Workers;
namespace Verification.Infrastructure.Configuration.Extensions;

public static class CaptureRegistration
{
    public static IServiceCollection AddCaptureProcessing(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(CaptureProcessingOptions.SectionName).Get<CaptureProcessingOptions>() ?? new CaptureProcessingOptions();
        var policy = configuration.GetSection("Captures:CapturePolicy").Get<CapturePolicy>() ?? new CapturePolicy();

        if (string.IsNullOrWhiteSpace(options.ConsumerGroup) ||
        string.IsNullOrWhiteSpace(options.QualityConsumerGroup) || options.QualityConsumerGroup == options.ConsumerGroup ||
        string.IsNullOrWhiteSpace(options.Container) || options.WebhookKey.Length is < 32 or > 128 ||
        policy.UploadMinutes is < 1 or > 30 || policy.MaximumBytes is < 1 or > 104857600 ||
        policy.MaximumRevisions is < 1 or > 20 || policy.MaximumAttempts is < 1 or > 20 ||
        options.StorageNetworkTimeoutSeconds is < 1 or > 60 || options.StorageRetryAttempts is < 0 or > 5 ||
        options.NotificationTimeoutSeconds is < 5 or > 120)
        {
            throw new InvalidOperationException("Invalid capture processing configuration.");
        }

        services.AddCaptureObjectStorage(configuration, options.LocalEmulator, options.EmulatorHost,
                options.StorageNetworkTimeoutSeconds, options.StorageRetryAttempts);

        services.AddScoped<IBlobStorage, CaptureBlobStorage>();
        services.AddScoped<IUploadNotificationQueue, UploadNotificationQueue>();

        services.AddSingleton<Verification.Infrastructure.Resilience.ProviderCircuits>();
        services.AddSingleton(options);
        services.AddSingleton(policy);
        services.AddSingleton(TimeProvider.System);
        services.TryAddSingleton<IConfiguration>(configuration);
        services.AddScoped<SnapshotQualityAnalyzer>();
        services.AddScoped<ICaptureRepository, CaptureRepository>();
        services.TryAddScoped<IScannerGrantRepository, ScannerGrantRepository>();
        services.AddScoped<IProgressWriter, ProgressWriter>();
        services.AddScoped<IProgressReader, ProgressReader>();
        services.AddScoped<UploadAuthorizationService>();
        services.AddScoped<CaptureIngestionService>();
        services.AddScoped<CaptureProcessingService>();
        services.AddSecretCipher(configuration);
        services.AddScoped<ScannerDocumentSelectionService>();
        services.AddScoped<IValidator<SelectScannerDocument>, SelectScannerDocumentValidator>();
        services.AddScoped<IDocumentProgressSink, DocumentProgressService>();
        services.AddScoped<IValidator<Verification.Application.DTOs.Captures.AuthorizeCaptureCommand>, AuthorizeCaptureCommandValidator>();
        services.AddScoped<DeliveryLeaseRepository>();
        services.AddScoped<NotificationPump>();
        services.AddScoped<OutboxRelay>();
        services.AddKafkaMessaging(options.KafkaBootstrapServers);
        services.AddScoped<Commons.Infrastructure.Messaging.Persistence.Services.RejectedEventStore<VerificationDbContext>>();
        services.AddScoped<CaptureStateEventHandler>();
        services.AddScoped<CaptureQualityEventHandler>();
        services.AddScoped<DocumentOutcomeEventHandler>();
        return services;
    }

    public static IServiceCollection AddCaptureQualityWorker(this IServiceCollection services) =>
        services.AddHostedService<CaptureQualityWorker>();

    public static IServiceCollection AddCaptureWorkerPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<VerificationDbContext>(builder => builder.UseNpgsql(DatabaseConnection.Read(configuration)));
        services.AddScoped<IVerificationSessionRepository, VerificationSessionRepository>();
        services.TryAddSingleton<Commons.Infrastructure.Persistence.Copy.Services.PostgresCopyWriter>();
        services.AddScoped<Commons.Infrastructure.Persistence.Transactions.EfUnitOfWork<VerificationDbContext>>();
        services.AddScoped<ISessionOperationStore, SessionOperationStore>();
        return services.AddCaptureProcessing(configuration);
    }
}
