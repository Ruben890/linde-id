namespace Documents.Infrastructure.Ocr.Recognition;

internal static class MrzLineReader
{
    public const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789<";

    internal static bool HasShape(IReadOnlyList<string> rows)
    {
        return HasDimensions(rows) && rows.All(row => row.All(Alphabet.Contains));
    }

    internal static bool HasDimensions(IReadOnlyList<string> rows)
    {
        var width = rows.Count == 2 ? 44 : 30;
        return rows.Count is 2 or 3 && rows.All(row => row.Length == width);
    }
}
