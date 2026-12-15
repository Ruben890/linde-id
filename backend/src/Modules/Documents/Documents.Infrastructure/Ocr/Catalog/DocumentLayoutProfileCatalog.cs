using System.Reflection;
using Documents.Domain.Enums;

namespace Documents.Infrastructure.Ocr.Catalog;

public sealed record DocumentLayoutProfile(string Profile, string Name, string Country, DocumentKind Kind,
    int? Edition, string Front, string? Back);

public static class DocumentLayoutProfileCatalog
{
    public static IReadOnlyList<DocumentLayoutProfile> Discover() =>
        typeof(DocumentLayoutProfileAttribute).Assembly.DefinedTypes
            .SelectMany(type => type.GetCustomAttributes<DocumentLayoutProfileAttribute>())
            .Select(attribute => new DocumentLayoutProfile(attribute.Profile, attribute.Name, attribute.Country,
                attribute.Kind, attribute.Edition, attribute.Front, attribute.Back))
            .OrderBy(item => item.Profile, StringComparer.Ordinal)
            .ThenBy(item => item.Edition)
            .ToArray();
}
