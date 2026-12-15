using Commons.Contracts.Documents.Enums;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Documents.Application.DTOs.Documents;
using Documents.Application.Interfaces;
using Documents.Domain.Enums;
using Documents.Infrastructure.Ocr.Interfaces;

namespace Documents.Infrastructure.Ocr.Profiles.Dominican;

// Conservative printed-field profile. OCR text is transient and must never be logged.
public sealed partial class DominicanFrontProfile : IDocumentTextProfile, IFrontOcrDiagnosticsProfile
{
    (bool Country, bool Title, bool Number, bool BirthDate, bool ExpiryDate)
        IFrontOcrDiagnosticsProfile.InspectFront(string text) => Inspect(text);

    public ExtractedDocument Interpret(string text)
    {
        if (text.Length > 16384)
        {
            return new();
        }
        var normalized = Normalize(text);
        if (!normalized.Contains("REPUBLICA DOMINICANA", StringComparison.Ordinal) ||
            !normalized.Contains("CEDULA DE IDENTIDAD", StringComparison.Ordinal))
        {
            return new();
        }
        var numbers = Number().Matches(normalized);
        var birth = ReadDate(Birth().Match(normalized));
        var expiry = ReadDate(Expiry().Match(normalized));
        if (numbers.Count != 1)
        {
            return new() { Reason = DocumentFailureReason.DOCUMENT_NUMBER_UNREADABLE };
        }
        if (birth is null)
        {
            return new() { Reason = DocumentFailureReason.BIRTH_DATE_UNREADABLE };
        }
        if (expiry is null)
        {
            return new() { Reason = DocumentFailureReason.EXPIRY_DATE_UNREADABLE };
        }
        var number = ReadNumber(numbers[0]);
        return new ExtractedDocument
        {
            Status = ExtractionStatus.CoherentText,
            Side = DocumentSide.Front,
            Kind = DocumentKind.NationalId,
            Country = "DOM",
            Nationality = "DOM",
            DocumentNumber = number,
            NationalIdentifier = number,
            PrintedNames = DominicanPrintedNames.Read(text),
            BirthDateCode = birth,
            ExpiryDateCode = expiry
        };
    }

    internal static string Normalize(string text)
    {
        var value = new string(text.Normalize(NormalizationForm.FormD)
            .Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            .Select(character => character switch
            {
                '‐' or '‑' or '‒' or '–' or '−' => '-',
                _ => char.ToUpperInvariant(character)
            }).ToArray());
        return Regex.Replace(value, @"\s+", " ", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50));
    }

    internal static bool ConsistentDates(string original, string candidate, bool allowMissingCandidate = false)
    {
        var before = Normalize(original);
        var after = Normalize(candidate);
        foreach (var pattern in new[] { Birth(), Expiry() })
        {
            var previous = ReadDate(pattern.Match(before));
            var current = ReadDate(pattern.Match(after));
            if (previous is not null && previous != current && !(allowMissingCandidate && current is null))
            {
                return false;
            }
        }
        return true;
    }

    internal static bool HasConsistentDateCandidates(string text)
    {
        var normalized = Normalize(text);
        return new[] { Birth(), Expiry() }.All(pattern => pattern.Matches(normalized)
            .Select(ReadDate).Where(date => date is not null).Distinct().Take(2).Count() <= 1);
    }

    internal static bool ConsistentNumber(string original, string candidate)
    {
        var before = Number().Matches(Normalize(original));
        var after = Number().Matches(Normalize(candidate));
        return before.Count <= 1 && after.Count == 1 &&
            (before.Count == 0 || ReadNumber(before[0]) == ReadNumber(after[0]));
    }

    internal static string ReadNumber(Match match) => string.Concat(match.Value.Where(char.IsAsciiDigit));

    internal static bool HasBirthDate(string text) => ReadDate(Birth().Match(Normalize(text))) is not null;

    internal static bool HasExpiryDate(string text) => ReadDate(Expiry().Match(Normalize(text))) is not null;

    internal static (bool Country, bool Title, bool Number, bool BirthDate, bool ExpiryDate) Inspect(string text)
    {
        var normalized = Normalize(text);
        return (normalized.Contains("REPUBLICA DOMINICANA", StringComparison.Ordinal),
            normalized.Contains("CEDULA DE IDENTIDAD", StringComparison.Ordinal),
            Number().IsMatch(normalized), ReadDate(Birth().Match(normalized)) is not null,
            ReadDate(Expiry().Match(normalized)) is not null);
    }

    private static string? ReadDate(Match match)
    {
        if (!match.Success)
        {
            return null;
        }
        var value = Regex.Replace(match.Groups[1].Value, @"\s+", " ", RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(50));
        string[] formats = ["dd-MM-yyyy", "dd/MM/yyyy", "dd MM yyyy", "dd MMMM yyyy", "d MMMM yyyy"];
        return DateOnly.TryParseExact(value, formats, CultureInfo.GetCultureInfo("es-DO"), DateTimeStyles.None, out var date)
            ? date.ToString("yyMMdd", CultureInfo.InvariantCulture) : null;
    }

    [GeneratedRegex(@"(?<!\d)[0-9]{3}\s*-\s*[0-9]{7}\s*-\s*[0-9](?!\d)", RegexOptions.CultureInvariant, 50)]
    internal static partial Regex Number();

    [GeneratedRegex(@"FECHA DE NACIMIENTO\s*:?\s*(\d{1,2}[-/ ](?:\d{2}|[A-Z]+)[-/ ]\d{4})", RegexOptions.CultureInvariant, 50)]
    private static partial Regex Birth();

    [GeneratedRegex(@"(?:FECHA DE EXPIRACION|VIGENCIA HASTA)\s*:?\s*(\d{1,2}[-/ ](?:\d{2}|[A-Z]+)[-/ ]\d{4})", RegexOptions.CultureInvariant, 50)]
    private static partial Regex Expiry();
}
