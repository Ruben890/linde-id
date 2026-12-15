namespace Commons.Contracts.Documents.Formatting;

public static class DocumentNumberBinding
{
    public static string? Normalize(string? value)
    {
        if (value is null || value.Length is < 2 or > 40 ||
            value.Any(character => !char.IsAsciiLetterOrDigit(character) && character is not (' ' or '-')))
        {
            return null;
        }
        var normalized = new string(value.Where(char.IsAsciiLetterOrDigit).Select(char.ToUpperInvariant).ToArray());
        return normalized.Length is >= 2 and <= 32 ? normalized : null;
    }

    public static string Purpose(Guid tenantId, Guid verificationId) => $"document-number:v1:{tenantId:N}:{verificationId:N}";
}
