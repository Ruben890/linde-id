namespace LindeId.Connector.Documents.ValueObjects;

/// <summary>Identificador validado de diseño documental; no constituye evidencia de clasificación.</summary>
public sealed record DocumentTagId
{
    /// <summary>Valor estable del tag, sin espacios ni datos personales.</summary>
    public string Value { get; }

    /// <summary>Identificador validado de diseño documental; no constituye evidencia de clasificación.</summary>
    public DocumentTagId(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 64 ||
            !value.All(character => char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character) || character is '.' or '-' or '_' or ':'))
        {
            throw new ArgumentException("Invalid document tag identifier.");
        }
        Value = value;
    }
}
