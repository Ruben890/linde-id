using Commons.Infrastructure.Ocr.Models;

namespace Documents.Infrastructure.Ocr.Profiles.Dominican;

internal static class DominicanLegacyBackLayoutEvidence
{
    public static bool Matches(IReadOnlyList<OcrLayoutLine> lines)
    {
        var rows = lines.Select(line => (Line: line, Text: DominicanFrontProfile.Normalize(line.Text).Trim()))
            .ToArray();
        var school = Find(rows, "COLEGIO ELECTORAL");
        var location = Find(rows, "UBICACION DEL COLEGIO");
        var residence = Find(rows, "DIRECCION DE RESIDENCIA");
        var birthRegistry = Find(rows, "REGISTRO DE NACIMIENTO");
        if (location is null || birthRegistry is null ||
            birthRegistry.Left - location.Left < .2f || birthRegistry.Left <= location.Left + location.Width)
        {
            return false;
        }

        if (school is not null && !IsAboveInColumn(school, location))
        {
            return false;
        }

        if (school is not null && residence is not null)
        {
            return IsAboveInColumn(location, residence);
        }

        var address = residence ?? Find(rows, "DIRECCION");
        var municipality = Find(rows, "MUNICIPIO");
        return address is not null && municipality is not null &&
            IsAboveInColumn(location, address) && IsAboveInColumn(address, municipality);
    }

    private static bool IsAboveInColumn(OcrLayoutLine upper, OcrLayoutLine lower) =>
        upper.Top + .025f < lower.Top && Math.Abs(upper.Left - lower.Left) < .06f;

    private static OcrLayoutLine? Find((OcrLayoutLine Line, string Text)[] rows, string label)
    {
        var matches = rows.Where(row => row.Line.Top is >= 0 and < .65f &&
            row.Text.StartsWith(label, StringComparison.Ordinal) &&
            (row.Text.Length == label.Length || !char.IsLetterOrDigit(row.Text[label.Length])))
            .Take(2).ToArray();
        return matches.Length == 1 ? matches[0].Line : null;
    }
}
