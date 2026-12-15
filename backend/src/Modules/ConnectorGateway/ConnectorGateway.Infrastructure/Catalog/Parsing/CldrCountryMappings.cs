using System.Globalization;
using System.Text.Json;

namespace ConnectorGateway.Infrastructure.Catalog.Parsing;

// ACL for the pinned CLDR 48 / ISO 3166-1 snapshot. No country is a sentinel.
internal static class CldrCountryMappings
{
    private const int ExpectedCountryCount = 249;

    public static Dictionary<string, string> Read(JsonElement mappings, JsonElement aliases)
    {
        var removed = aliases.GetProperty("supplemental").GetProperty("metadata")
            .GetProperty("alias").GetProperty("territoryAlias");
        var countries = new Dictionary<string, string>(StringComparer.Ordinal);
        var numericCodes = new HashSet<int>();
        foreach (var entry in mappings.GetProperty("supplemental").GetProperty("codeMappings").EnumerateObject())
        {
            if (entry.Name.Length != 2 || removed.TryGetProperty(entry.Name, out _))
            {
                continue;
            }
            if (!entry.Value.TryGetProperty("_numeric", out var numeric))
            {
                continue;
            }
            if (!int.TryParse(numeric.GetString(), NumberStyles.None, CultureInfo.InvariantCulture, out var number))
            {
                throw InvalidCatalog();
            }
            // CLDR also contains private-use and non-ISO territory codes.
            if (number is <= 0 or >= 900)
            {
                continue;
            }
            if (!entry.Value.TryGetProperty("_alpha3", out var alpha3) ||
                alpha3.GetString() is not { Length: 3 } code ||
                !entry.Name.All(char.IsAsciiLetterUpper) || !code.All(char.IsAsciiLetterUpper) ||
                !numericCodes.Add(number) || !countries.TryAdd(entry.Name, code) || !countries.TryAdd(code, code))
            {
                throw InvalidCatalog();
            }
        }
        if (numericCodes.Count != ExpectedCountryCount)
        {
            throw InvalidCatalog();
        }
        return countries;
    }

    private static InvalidOperationException InvalidCatalog() =>
        new("Invalid or incomplete country catalog; retained previous snapshot.");
}
