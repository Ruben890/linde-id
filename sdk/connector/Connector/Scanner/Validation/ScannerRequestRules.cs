using System.Text.Json;
using LindeId.Connector.Scanner.Enums;

namespace LindeId.Connector.Scanner.Validation;

internal static class ScannerRequestRules
{
    public static bool IsValidProfile(JsonElement body, bool required)
    {
        if (!body.TryGetProperty("documentProfile", out var value) || value.ValueKind == JsonValueKind.Null)
        {
            return !required;
        }
        return value.ValueKind == JsonValueKind.String && Enum.TryParse<ScannerDocumentType>(value.GetString(), out var profile) &&
            Enum.IsDefined(profile) && profile.ToString() == value.GetString();
    }
}
