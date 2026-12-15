namespace Documents.Infrastructure.Mrz;

// ICAO 9303 document rule; the parser library exposes fields but does not check their digits.
internal static class MrzChecksum
{
    public static bool Matches(string value, char expected)
    {
        if (!char.IsAsciiDigit(expected))
        {
            return false;
        }
        ReadOnlySpan<int> weights = [7, 3, 1];
        var sum = 0;
        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            var digit = character switch
            {
                '<' => 0,
                >= '0' and <= '9' => character - '0',
                >= 'A' and <= 'Z' => character - 'A' + 10,
                _ => -1
            };
            if (digit < 0)
            {
                return false;
            }
            sum += digit * weights[index % weights.Length];
        }
        return sum % 10 == expected - '0';
    }

    public static bool Valid(IReadOnlyList<string> lines)
    {
        if (lines.Count == 2 && lines[0].Length == 44 && lines[1].Length == 44)
        {
            var data = lines[1];
            var optional = data[28..42];
            return Matches(data[..9], data[9]) && Matches(data[13..19], data[19]) &&
                Matches(data[21..27], data[27]) &&
                (Matches(optional, data[42]) || (data[42] == '<' && optional.All(value => value == '<'))) &&
                Matches(data[..10] + data[13..20] + data[21..43], data[43]);
        }
        if (lines.Count == 3 && lines.All(line => line.Length == 30))
        {
            return ValidTd1DataRows(lines[0], lines[1]);
        }
        return false;
    }

    internal static bool ValidTd1DataRows(string first, string second) =>
        first.Length == 30 && second.Length == 30 &&
        ValidTd1IndividualChecks(first, second) && ValidTd1Composite(first, second);

    public static bool FailsOnlyTd1Composite(string first, string second) =>
        first.Length == 30 && second.Length == 30 && char.IsAsciiDigit(second[29]) &&
        ValidTd1IndividualChecks(first, second) && !ValidTd1Composite(first, second);

    private static bool ValidTd1IndividualChecks(string first, string second) =>
        ValidTd1Number(first) && Matches(second[..6], second[6]) && Matches(second[8..14], second[14]);

    internal static bool ValidTd1Composite(string first, string second) =>
        Matches(first[5..30] + second[..7] + second[8..15] + second[18..29], second[29]);

    internal static bool ValidTd1Number(string first)
    {
        if (first[14] != '<')
        {
            return Matches(first[5..14], first[14]);
        }
        // ICAO 9303 Part 5: the optional field starts with the remaining number,
        // followed by its check digit and a mandatory filler. Never infer a digit.
        var end = first.IndexOf('<', 15);
        if (end < 17 || first[5..14].Contains('<', StringComparison.Ordinal))
        {
            return false;
        }
        return Matches(first[5..14] + first[15..(end - 1)], first[end - 1]);
    }
}
