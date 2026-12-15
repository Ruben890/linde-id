using Commons.Infrastructure.Ocr.Models;
using Documents.Infrastructure.Ocr.Models;

namespace Documents.Infrastructure.Ocr.Profiles.Dominican;

internal static class DominicanPrintedNames
{
    private const string Given = "NOMBRE";
    private const string Family = "APELLIDO";

    public static string? Read(string text)
    {
        var lines = text.Split('\n').Select(line => DominicanFrontProfile.Normalize(line).Trim()).ToArray();
        var given = ReadField(lines, Given);
        var family = ReadField(lines, Family);
        return given is null || family is null ? null : family + "<<" + given;
    }

    public static string AppendSpatialFields(string text, IReadOnlyList<OcrLine> lines)
    {
        var given = FindBelowLabel(lines, Given);
        var family = FindBelowLabel(lines, Family);
        return string.Join('\n', new[] { text, given, family }.OfType<string>());
    }

    public static string AppendLegacyFields(string text, IReadOnlyList<OcrLayoutLine> lines)
    {
        if (Read(text) is not null)
        {
            return text;
        }

        var names = lines.Where(line => line.Left is >= 0 and <= .16f && line.Top is >= .65f and <= .94f &&
                line.Width is > 0 and <= .68f && line.Height is >= .023f and <= .11f &&
                line.Top + line.Height <= .995f)
            .Select(line => (Line: line, Text: DominicanFrontProfile.Normalize(line.Text).Trim()))
            .Where(row => NormalizeValue(row.Text) is not null)
            .OrderBy(row => row.Line.Top)
            .Take(3).ToArray();
        if (names.Length != 2)
        {
            return text;
        }

        var given = names[0];
        var family = names[1];
        var verticalGap = family.Line.Top - (given.Line.Top + given.Line.Height);
        if (Math.Abs(given.Line.Left - family.Line.Left) > .05f ||
            verticalGap < -.01f || verticalGap > .065f)
        {
            return text;
        }

        return string.Join('\n', text, Given + ": " + given.Text, Family + ": " + family.Text);
    }

    private static string? ReadField(string[] lines, string label)
    {
        var values = lines.Select(line => ReadLabeledValue(line, label)).OfType<string>()
            .Distinct(StringComparer.Ordinal).Take(2).ToArray();
        return values.Length == 1 ? values[0] : null;
    }

    private static string? ReadLabeledValue(string line, string label)
    {
        var end = line.IndexOfAny([' ', ':']);
        if (end < 0 || !IsLabel(line[..end], label))
        {
            return null;
        }

        return NormalizeValue(line[(end + 1)..].TrimStart(':'));
    }

    private static string? FindBelowLabel(IReadOnlyList<OcrLine> lines, string label)
    {
        var anchors = lines.Where(line => IsLabel(DominicanFrontProfile.Normalize(line.Text)
            .Trim().TrimEnd(':').TrimEnd(), label)).Take(2).ToArray();
        if (anchors.Length != 1)
        {
            return null;
        }

        var anchor = anchors[0].Bounds;
        var candidates = lines.Where(line => line.Bounds.Top >= anchor.Bottom &&
                line.Bounds.Top - anchor.Bottom <= Math.Max(anchor.Height, line.Bounds.Height) * 2 &&
                Math.Abs(line.Bounds.Left - anchor.Left) <= Math.Max(anchor.Height, line.Bounds.Height) &&
                NormalizeValue(DominicanFrontProfile.Normalize(line.Text)) is not null)
            .OrderBy(line => line.Bounds.Top)
            .Take(2).ToArray();
        if (candidates.Length == 0 ||
            (candidates.Length == 2 && candidates[1].Bounds.Top < candidates[0].Bounds.Bottom))
        {
            return null;
        }

        var first = candidates[0];
        if (candidates.Length == 2)
        {
            var second = candidates[1];
            if (second.Bounds.Top - first.Bounds.Bottom <= first.Bounds.Height &&
                Math.Abs(first.Bounds.Left - second.Bounds.Left) <= first.Bounds.Height)
            {
                return label + ": " + first.Text + " " + second.Text;
            }
        }

        return label + ": " + first.Text;
    }

    private static bool IsLabel(string value, string label) => value == label || value == label + "S";

    private static string? NormalizeValue(string text)
    {
        var value = text.Trim();
        return value.Length > 0 && value.All(character => char.IsAsciiLetterUpper(character) || character == ' ') &&
            !IsLabel(value, Given) && !IsLabel(value, Family)
            ? value.Replace(' ', '<') : null;
    }
}
