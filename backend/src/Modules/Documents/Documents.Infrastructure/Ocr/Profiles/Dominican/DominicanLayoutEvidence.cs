using System.Text.RegularExpressions;
using Commons.Infrastructure.Ocr.Models;
using Documents.Application.DTOs.Documents;
using Documents.Domain.Enums;
using Documents.Infrastructure.Ocr.Catalog;
using Documents.Infrastructure.Ocr.Interfaces;
using Microsoft.Extensions.Logging;

namespace Documents.Infrastructure.Ocr.Profiles.Dominican;

[DocumentLayoutProfile("rd.dni", "Cédula de República Dominicana", "DOM", DocumentKind.NationalId, 2014, DominicanLayoutEvidence.LegacyFront, DominicanLayoutEvidence.LegacyBack)]
[DocumentLayoutProfile("rd.dni", "Cédula de República Dominicana", "DOM", DocumentKind.NationalId, 2026, DominicanLayoutEvidence.CurrentFront, DominicanLayoutEvidence.CurrentBack)]
internal sealed class DominicanLayoutEvidence : IOcrLayoutProfile
{
    private static readonly Regex BloodTypeLabel = new(
        @"\bSANGRE\b", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50));

    private const string CurrentFront = "rd.current-dni.2026.front";
    private const string CurrentBack = "rd.current-dni.2026.back";
    private const string LegacyFront = "rd.legacy-dni.2014.front";
    private const string LegacyBack = "rd.legacy-dni.2014.back";

    private static readonly DocumentLayoutTags Current = new(CurrentFront, CurrentBack);
    internal static readonly DocumentLayoutTags Legacy = new(LegacyFront, LegacyBack);

    public DocumentTextReadResult? Recognize(string text, IReadOnlyList<OcrLayoutLine> lines,
        DocumentInput input, ILogger logger)
    {
        var hasLegacyBackLayout = DominicanLegacyBackLayoutEvidence.Matches(lines);
        var layout = hasLegacyBackLayout ? Legacy : Detect(lines);
        if (layout is null)
        {
            return null;
        }

        if (input.Side == DocumentSide.Front && !hasLegacyBackLayout && layout == Legacy)
        {
            text = DominicanPrintedNames.AppendLegacyFields(text, lines);
            logger.LogInformation("ocr.operation legacy_front_names_available {NamesAvailable}",
                DominicanPrintedNames.Read(text) is not null);
        }

        return new(text, layout: layout, hasLegacyBackLayout: hasLegacyBackLayout);
    }

    public DocumentLayoutTags? Detect(IReadOnlyList<OcrLayoutLine> lines)
    {
        var text = lines.Select(line => (Line: line, Text: DominicanFrontProfile.Normalize(line.Text).Trim())).ToArray();
        var issuer = text.Where(row => row.Line.Top < .24f &&
            row.Text.Contains("JUNTA CENTRAL ELECTORAL", StringComparison.Ordinal)).ToArray();
        var country = text.Where(row => row.Line.Top < .15f &&
            (row.Text is "REPUBLICA" or "REPUBLICA DOMINICANA")).ToArray();
        if (issuer.Length != 1 || country.Length != 1)
        {
            return null;
        }

        var hasBloodType = text.Any(row => row.Line.Top is > .25f and < .8f && row.Line.Left is > .18f and < .72f &&
            BloodTypeLabel.IsMatch(row.Text));
        var canCount = text.Count(row => row.Line.Left >= .88f && row.Line.Top < .57f &&
            row.Line.Height >= .14f && row.Line.Width is > 0 and <= .09f &&
            row.Text.Length == 6 && row.Text.All(char.IsAsciiDigit));
        var currentHeader = issuer[0].Line.Left > country[0].Line.Left + .10f &&
            Math.Abs(issuer[0].Line.Top - country[0].Line.Top) < .09f;
        var legacyHeader = Math.Abs(issuer[0].Line.Left - country[0].Line.Left) < .08f &&
            issuer[0].Line.Top > country[0].Line.Top + .025f;

        if (canCount == 1 && currentHeader && !hasBloodType)
        {
            return Current;
        }
        return legacyHeader && canCount == 0 && (hasBloodType || HasLegacyFieldOrder(text)) ? Legacy : null;
    }

    private static bool HasLegacyFieldOrder(IReadOnlyList<(OcrLayoutLine Line, string Text)> text)
    {
        var place = FindField(text, "LUGAR DE NACIMIENTO");
        var birth = FindField(text, "FECHA DE NACIMIENTO");
        var expiry = FindField(text, "FECHA DE EXPIRACION");
        return place is not null && birth is not null && expiry is not null &&
            place.Top + .025f < birth.Top && birth.Top + .025f < expiry.Top &&
            Math.Abs(place.Left - birth.Left) < .06f && Math.Abs(birth.Left - expiry.Left) < .06f;
    }

    private static OcrLayoutLine? FindField(IReadOnlyList<(OcrLayoutLine Line, string Text)> text, string label)
    {
        var matches = text.Where(row => row.Line.Top is > .24f and < .95f &&
            row.Text.StartsWith(label, StringComparison.Ordinal) &&
            (row.Text.Length == label.Length || !char.IsLetterOrDigit(row.Text[label.Length])))
            .Take(2).ToArray();
        return matches.Length == 1 ? matches[0].Line : null;
    }
}
