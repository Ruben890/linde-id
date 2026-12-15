using ConnectorGateway.Domain.Enums;

namespace ConnectorGateway.Domain.Entities;

public sealed class DocumentTag
{
    private DocumentTag()
    {
    }

    public string Id { get; private set; } = string.Empty;
    public string IssuingCountryAlpha3 { get; private set; } = string.Empty;
    public CatalogDocumentKind DocumentKind { get; private set; }
    public bool IsEnabled { get; private set; }
    public CatalogDocumentSide Side { get; private set; }
    public string? Profile { get; private set; }
    public string? ProfileName { get; private set; }
    public int? Edition { get; private set; }

    public void SetProfile(string profile, string name, int? edition)
    {
        if (string.IsNullOrWhiteSpace(profile) || profile.Length > 64 ||
            string.IsNullOrWhiteSpace(name) || name.Length > 120 || edition is < 1 or > 9999)
        {
            throw new ArgumentException("Invalid document profile metadata.");
        }
        Profile = profile;
        ProfileName = name;
        Edition = edition;
    }

    public static DocumentTag Create(string id, string country, CatalogDocumentKind kind, bool enabled = true)
    {
        if (id is not { Length: >= 1 and <= 64 } || !id.All(character =>
            char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character) || character is '.' or '-' or '_' or ':'))
        {
            throw new ArgumentException("Invalid document tag identifier.");
        }
        var tag = new DocumentTag { Id = id };
        tag.Configure(country, kind, enabled);
        return tag;
    }

    public void Configure(string country, CatalogDocumentKind kind, bool enabled)
    {
        if (country is not { Length: 3 } || !country.All(char.IsAsciiLetterUpper) || !Enum.IsDefined(kind))
        {
            throw new ArgumentException("Invalid document tag definition.");
        }
        IssuingCountryAlpha3 = country;
        DocumentKind = kind;
        IsEnabled = enabled;
    }

    public void SetSide(CatalogDocumentSide side)
    {
        if (!Enum.IsDefined(side))
        {
            throw new ArgumentException("Invalid document side.");
        }
        Side = side;
    }
}
