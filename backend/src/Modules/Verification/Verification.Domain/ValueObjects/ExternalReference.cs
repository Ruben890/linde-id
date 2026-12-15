namespace Verification.Domain.ValueObjects;

public sealed record ExternalReference
{
    public string Value { get; }

    public ExternalReference(string value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > 128 ||
            value.Any(character => !char.IsAsciiLetterOrDigit(character) && character != '_' && character != '-'))
        {
            throw new ArgumentException("Use an opaque reference of 1-128 ASCII letters, digits, underscore or hyphen.");
        }

        Value = value;
    }
}
