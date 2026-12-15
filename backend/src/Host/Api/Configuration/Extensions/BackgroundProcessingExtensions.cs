using Verification.Infrastructure.Persistence.Repositories;
using Verification.Infrastructure.Storage;
using LindeId.Api.Configuration.Enums;
using LindeId.Api.Configuration.Options;
using Documents.Infrastructure.Configuration.Extensions;
using Verification.Infrastructure.Configuration.Extensions;
using Verification.Infrastructure.Messaging.Workers;

namespace LindeId.Api.Configuration.Extensions;

public static class BackgroundProcessingExtensions
{
    public static void AddBackgroundProcessing(this WebApplicationBuilder builder)
    {
        var section = builder.Configuration.GetSection(BackgroundProcessingOptions.SectionName);
        var options = section.Get<BackgroundProcessingOptions>() ?? new();
        builder.Services.AddOptions<BackgroundProcessingOptions>().Bind(section)
            .Validate(value => Enum.IsDefined(value.Role), "Invalid background processing role.")
            .ValidateOnStart();
        if (options.Role != ProcessingRole.Integrated)
        {
            return;
        }
        builder.Services.AddHostedService<IngestionWorker>();
        builder.Services.AddHostedService<OrchestratorWorker>();
        builder.Services.AddCaptureQualityWorker();
        builder.Services.AddHostedService<DocumentOutcomeWorker>();
        builder.Services.AddScoped<DocumentCaptureCleanupRepository>();
        builder.Services.AddScoped<DocumentCaptureCleanup>();
        builder.Services.AddHostedService<DocumentCaptureCleanupWorker>();
        builder.Services.AddDocumentValidation(builder.Configuration);
        builder.Services.AddDocumentExtraction(builder.Configuration);
        builder.Services.AddScoped<Documents.Infrastructure.Transport.Interfaces.IObservationTransport, LindeId.Api.Composition.Adapters.LocalObservationTransport>();
    }
}
