using System.Text.RegularExpressions;
using Documents.Infrastructure.Mrz.Interfaces;

namespace Documents.Infrastructure.Mrz.Profiles.Dominican;

public sealed class DominicanMrzProfile : IMrzNationalIdProfile
{
    private static readonly Regex NationalIdentifier = new(@"(?:^|<)([0-9]{11})(?:<|$)",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking, TimeSpan.FromMilliseconds(50));

    public string Country => "DOM";

    public bool AllowsIssuerReviewAfterCompositeMismatch => true;

    public string? ReadNationalIdentifier(IReadOnlyList<string> lines, string documentNumber)
    {
        var match = NationalIdentifier.Match(lines[0][15..]);
        if (match.Success)
        {
            return match.Groups[1].Value;
        }
        // Legacy TD1 stores the national identifier in its checksum-validated extended number.
        return lines[0][14] == '<' && documentNumber.Length == 11 && documentNumber.All(char.IsAsciiDigit)
            ? documentNumber : null;
    }
}
