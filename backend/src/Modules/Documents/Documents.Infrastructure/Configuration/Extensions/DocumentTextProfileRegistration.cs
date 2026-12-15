using Documents.Application.Interfaces;
using Documents.Application.Services;
using Documents.Infrastructure.Mrz;
using Documents.Infrastructure.Mrz.Interfaces;
using Documents.Infrastructure.Mrz.Profiles.Dominican;
using Documents.Infrastructure.Ocr.Profiles.Dominican;
using Microsoft.Extensions.DependencyInjection;
using SpanishMrzProfile = Documents.Infrastructure.Mrz.Profiles.SpanishMrzProfile;

namespace Documents.Infrastructure.Configuration.Extensions;

internal static class DocumentTextProfileRegistration
{
    internal static IServiceCollection AddDocumentTextProfiles(this IServiceCollection services)
    {
        services.AddSingleton<IMrzNationalIdProfile, DominicanMrzProfile>();
        services.AddSingleton<IDocumentPairNames, DominicanMrzNames>();
        services.AddSingleton<IMrzNationalIdProfile, SpanishMrzProfile>();
        services.AddSingleton<IMrzPassportProfile, DominicanPassportMrzProfile>();
        services.AddSingleton<MrzDocumentInterpreter>();
        services.AddSingleton<IDocumentTextProfile>(provider => provider.GetRequiredService<MrzDocumentInterpreter>());
        services.AddSingleton<IDocumentTextProfile, DominicanFrontProfile>();
        services.AddSingleton<IDocumentInterpreter, DocumentInterpreter>();
        return services;
    }
}
