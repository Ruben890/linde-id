namespace Documents.Domain.ValueObjects;

public sealed class DocumentEvidence
{
    public string Number { get; init; } = string.Empty;
    public string Country { get; init; } = string.Empty;
    public Enums.DocumentKind Kind { get; init; }
    public string? GivenNames { get; init; }
    public string? FamilyNames { get; init; }
    public DateOnly? DateOfBirth { get; init; }
    public DateOnly? IssuedAt { get; init; }
    public DateOnly? ExpiresAt { get; init; }
}
