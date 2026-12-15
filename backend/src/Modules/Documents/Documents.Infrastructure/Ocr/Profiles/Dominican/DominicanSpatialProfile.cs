using Documents.Application.DTOs.Documents;
using Documents.Infrastructure.Ocr.Interfaces;
using Documents.Infrastructure.Ocr.Models;

namespace Documents.Infrastructure.Ocr.Profiles.Dominican;

// Country-specific labels and geometry stay with the printed document profile.
internal sealed class DominicanSpatialProfile : ISpatialPrintedProfile
{
    private readonly DominicanFrontProfile profile = new();

    public bool CanRead(string text)
    {
        var normalized = DominicanFrontProfile.Normalize(text);
        return normalized.Contains("CEDULA", StringComparison.Ordinal) ||
            (normalized.Contains("REPUBLICA", StringComparison.Ordinal) &&
                normalized.Contains("DOMINICANA", StringComparison.Ordinal));
    }

    public ExtractedDocument Interpret(string text) => profile.Interpret(text);

    public bool IsConsistent(string original, string candidate) =>
        DominicanFrontProfile.ConsistentNumber(original, candidate) &&
        DominicanFrontProfile.ConsistentDates(original, candidate, allowMissingCandidate: true);

    public string ReadText(IReadOnlyList<OcrLine> lines)
    {
        var text = string.Join('\n', lines.Select(line => line.Text));
        var normalized = DominicanFrontProfile.Normalize(text);
        var country = normalized.Contains("REPUBLICA DOMINICANA", StringComparison.Ordinal)
            ? null : RejoinHeading(lines, "REPUBLICA", "DOMINICANA");
        var title = normalized.Contains("CEDULA DE IDENTIDAD", StringComparison.Ordinal)
            ? null : RejoinHeading(lines, "CEDULA DE", "IDENTIDAD", "IDENTIDAD Y ELECTORAL");
        var birth = DominicanFrontProfile.HasBirthDate(text) ? null :
            RejoinDate(lines, DominicanFrontProfile.HasBirthDate, "FECHA DE NACIMIENTO");
        var expiry = DominicanFrontProfile.HasExpiryDate(text) ? null :
            RejoinDate(lines, DominicanFrontProfile.HasExpiryDate, "FECHA DE EXPIRACION", "VIGENCIA HASTA");
        var candidate = string.Join('\n', new[] { country, title, birth, expiry, text }.OfType<string>());
        var consistent = DominicanFrontProfile.HasConsistentDateCandidates(candidate) ? candidate : text;
        return DominicanPrintedNames.AppendSpatialFields(consistent, lines);
    }

    private static string? RejoinDate(IReadOnlyList<OcrLine> lines, Func<string, bool> canReadDate,
        params string[] labels)
    {
        var anchors = lines.Select(line => (Line: line, Label: MatchDateLabel(line.Text, labels)))
            .Where(anchor => anchor.Label is not null).Take(2).ToArray();
        if (anchors.Length != 1)
        {
            return null;
        }

        var label = anchors[0].Label;
        var anchor = anchors[0].Line.Bounds;
        var candidates = lines.Where(line =>
            line.Bounds.Top >= anchor.Bottom &&
            line.Bounds.Top - anchor.Bottom <= anchor.Height * 2 &&
            Math.Abs(line.Bounds.Left - anchor.Left) < anchor.Height &&
            canReadDate(label + " " + line.Text)).Take(2).ToArray();
        return candidates.Length == 1 ? label + " " + candidates[0].Text : null;
    }

    private static string? MatchDateLabel(string value, string[] labels)
    {
        const string birthLabel = "FECHA DE NACIMIENTO";
        const string datePrefix = "FECHA DE ";
        var normalized = DominicanFrontProfile.Normalize(value).Trim().TrimEnd(':').TrimEnd();
        if (labels.Contains(normalized, StringComparer.Ordinal))
        {
            return normalized;
        }

        if (!labels.Contains(birthLabel, StringComparer.Ordinal) || normalized.Length != birthLabel.Length)
        {
            return null;
        }

        var differences = normalized.Zip(birthLabel).Count(pair => pair.First != pair.Second);
        var matchesPrefix = normalized.StartsWith(datePrefix, StringComparison.Ordinal) && differences == 1;
        var matchesSuffix = normalized.EndsWith(" DE NACIMIENTO", StringComparison.Ordinal) && differences <= 2;
        return matchesPrefix || matchesSuffix ? birthLabel : null;
    }

    private static string? RejoinHeading(IReadOnlyList<OcrLine> lines, string first, string second, string? fullSecond = null)
    {
        var starts = lines.Where(line => DominicanFrontProfile.Normalize(line.Text) == first).ToArray();
        if (starts.Length != 1)
        {
            return null;
        }

        var start = starts[0];
        var continuations = lines.Where(line =>
        {
            var text = DominicanFrontProfile.Normalize(line.Text);
            return (text == second || text == fullSecond) &&
                line.Bounds.Top >= start.Bounds.Bottom &&
                line.Bounds.Top - start.Bounds.Bottom < start.Bounds.Height * 2 &&
                Math.Abs(line.Bounds.Left - start.Bounds.Left) < start.Bounds.Height;
        }).Take(2).ToArray();
        return continuations.Length == 1 ? start.Text + " " + continuations[0].Text : null;
    }
}
