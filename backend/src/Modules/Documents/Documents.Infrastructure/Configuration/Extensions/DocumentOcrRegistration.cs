using Documents.Application.Interfaces;
using Commons.Infrastructure.Ocr.Configuration;
using Documents.Infrastructure.Configuration.Options;
using Documents.Infrastructure.Ocr;
using Documents.Infrastructure.Ocr.Interfaces;
using Documents.Infrastructure.Ocr.Profiles.Dominican;
using Documents.Infrastructure.Ocr.Recognition;
using Microsoft.Extensions.DependencyInjection;

namespace Documents.Infrastructure.Configuration.Extensions;

public static class DocumentOcrRegistration
{
    public static IServiceCollection AddDocumentOcr(this IServiceCollection services,
        DocumentProcessingOptions? options = null)
    {
        services.AddDocumentTextProfiles();
        services.AddAwsTextractOcr((options ?? new()).AwsRegion);
        services.AddSingleton<ISpatialPrintedProfile, DominicanSpatialProfile>();
        services.AddSingleton<IChecksumRereadProfile, DominicanChecksumReread>();
        services.AddSingleton<ITd1PartialRereadProfile, DominicanThirdMrzReread>();
        services.AddSingleton<DominicanTd1LineReread>();
        services.AddSingleton<ITd1LineRereadProfile>(provider => provider.GetRequiredService<DominicanTd1LineReread>());
        services.AddSingleton<CloudOcrTextAssembler>();
        services.AddSingleton<IOcrLayoutProfile, DominicanLayoutEvidence>();
        services.AddSingleton<IFrontOcrDiagnosticsProfile, DominicanFrontProfile>();
        services.AddSingleton<IDocumentTextReader, CloudDocumentTextReader>();
        services.AddSingleton<ICloudOcrDiagnostics, CloudOcrDiagnostics>();
        services.AddSingleton<IDocumentTagRecorder, DocumentTagRecorder>();
        return services;
    }
}
