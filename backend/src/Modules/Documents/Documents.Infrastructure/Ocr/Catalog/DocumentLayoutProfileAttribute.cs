using Documents.Domain.Enums;

namespace Documents.Infrastructure.Ocr.Catalog;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
internal sealed class DocumentLayoutProfileAttribute : Attribute
{
    public DocumentLayoutProfileAttribute(string profile, string name, string country, DocumentKind kind,
        int edition, string front, string back) : this(profile, name, country, kind, front)
    {
        Edition = edition;
        Back = back;
    }

    public DocumentLayoutProfileAttribute(string profile, string name, string country, DocumentKind kind,
        string front)
    {
        Profile = profile;
        Name = name;
        Country = country;
        Kind = kind;
        Front = front;
    }

    public string Profile { get; }
    public string Name { get; }
    public string Country { get; }
    public DocumentKind Kind { get; }
    public int? Edition { get; }
    public string Front { get; }
    public string? Back { get; }
}
