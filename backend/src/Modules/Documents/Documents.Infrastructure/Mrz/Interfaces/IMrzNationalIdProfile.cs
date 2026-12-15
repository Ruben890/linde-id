namespace Documents.Infrastructure.Mrz.Interfaces;

// Receives TD1 lines after the individual checks pass and never receives parser-library objects.
public interface IMrzNationalIdProfile
{
    string Country { get; }

    bool AllowsIssuerReviewAfterCompositeMismatch => false;

    string? ReadNationalIdentifier(IReadOnlyList<string> lines, string documentNumber);
}
