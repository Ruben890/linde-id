using System.Security.Cryptography;
using Commons.Infrastructure.Ocr.Interfaces;
using Commons.Infrastructure.Ocr.Models;
using Documents.Application.Interfaces;
using Documents.Domain.Enums;
using Documents.Infrastructure.Ocr.Images;
using Documents.Infrastructure.Ocr.Interfaces;
using Microsoft.Extensions.Logging;
using SkiaSharp;

namespace Documents.Infrastructure.Ocr.Profiles.Dominican;

internal sealed class DominicanTd1LineReread(IDocumentInterpreter interpreter,
    ILogger<DominicanTd1LineReread>? logger = null) : ITd1LineRereadProfile
{
    private const int RowWidth = 30;

    public async Task<string?> TryReadAsync(IReadOnlyList<OcrLayoutLine> lines, IOcrLayoutReader provider,
        byte[] image, CancellationToken token)
    {
        var anchors = FindAnchors(lines);
        if (anchors is null)
        {
            return null;
        }

        using var source = new OcrImage(image);
        return await ReadAnchoredRowsAsync(anchors, provider, source, token);
    }

    // The checksum profile has independently identified one ordered, complete TD1 block.
    internal async Task<string?> ReadAnchoredRowsAsync(OcrLayoutLine[] anchors, IOcrLayoutReader provider,
        OcrImage source, CancellationToken token)
    {
        var width = source.Bounds.Width;
        var height = source.Bounds.Height;
        var recovered = new string[anchors.Length];

        Array.Fill(recovered, string.Empty);

        for (var index = 0; index < anchors.Length; index++)
        {
            token.ThrowIfCancellationRequested();
            var region = Region(anchors, index, width, height);
            if (region.Height < 1 || region.Width < 1)
            {
                return null;
            }

            var rotation = DeskewAngle(anchors[index], width, height);
            recovered[index] = await ReadRowAsync(provider, source, region, rotation, index,
                enhanceContrast: true, token) ?? string.Empty;
        }

        // Isolate an OCR segmentation failure in the composite checksum row.
        // A different exposure treatment must supply the entire row independently.
        if (recovered[0].Length == RowWidth && recovered[1].Length == 0 && recovered[2].Length == RowWidth)
        {
            var region = Region(anchors, 1, width, height);
            recovered[1] = await ReadRowAsync(provider, source, region, 0, 1,
                enhanceContrast: false, token) ?? string.Empty;
        }

        var result = Confirm(recovered);
        logger?.LogInformation("ocr.td1.line_crop.finished {Recovered}", result is not null);
        return result;
    }

    private async Task<string?> ReadRowAsync(IOcrLayoutReader provider, OcrImage source, SKRect region,
        float rotation, int index, bool enhanceContrast, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var crop = source.Crop(region, 2f, rotationDegrees: rotation, enhanceContrast: enhanceContrast);
        try
        {
            var read = await provider.ReadLayoutAsync(crop, token);
            var observed = (read ?? []).Select(line => Compact(line.Text)).ToArray();
            var candidates = observed.Where(IsExactRow).Take(2).ToArray();
            if (candidates.Length == 1)
            {
                return candidates[0];
            }

            if (candidates.Length == 0 && read is not null && JoinAdjacentFragments(read) is { } merged)
            {
                logger?.LogInformation("ocr.td1.line_crop.joined_fragments {Row}", index + 1);
                return merged;
            }

            logger?.LogInformation(
                "ocr.td1.line_crop.no_unique_row {Row} {CandidateCount} {LongestObservedLength} {Enhanced}",
                index + 1, candidates.Length, observed.Select(row => row.Length).DefaultIfEmpty().Max(),
                enhanceContrast);
            return null;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(crop);
        }
    }

    internal static string? JoinAdjacentFragments(IReadOnlyList<OcrLayoutLine> segments)
    {
        if (segments.Count != 2)
        {
            return null;
        }

        var ordered = segments.OrderBy(segment => segment.Left).ToArray();
        var left = ordered[0];
        var right = ordered[1];
        var leftText = Compact(left.Text);
        var rightText = Compact(right.Text);
        var text = leftText + rightText;
        if (leftText.Length == 0 || rightText.Length == 0 || !IsExactRow(text) ||
            !HasFragmentBounds(left) || !HasFragmentBounds(right))
        {
            return null;
        }

        var gap = right.Left - (left.Left + left.Width);
        var cellWidth = (left.Width + right.Width) / RowWidth;
        var overlap = Math.Min(left.Top + left.Height, right.Top + right.Height) - Math.Max(left.Top, right.Top);
        return gap >= -.25f * cellWidth && gap <= cellWidth &&
            overlap >= .65f * Math.Max(left.Height, right.Height) ? text : null;
    }

    private static bool HasFragmentBounds(OcrLayoutLine line) =>
        line.Left >= 0 && line.Top >= 0 && line.Width > 0 && line.Height > 0 &&
        line.Left + line.Width <= 1 && line.Top + line.Height <= 1;

    internal string? Confirm(string[] rows)
    {
        if (rows is not [var first, _, var names] || !rows.All(IsExactRow) || !first.StartsWith('I') ||
            !first.AsSpan(2, 3).SequenceEqual("DOM") || !char.IsAsciiLetterUpper(names[0]) ||
            !names.Contains("<<", StringComparison.Ordinal) ||
            !names.All(character => char.IsAsciiLetterUpper(character) || character == '<'))
        {
            return null;
        }

        var text = string.Join('\n', rows);
        return interpreter.Interpret(text).Status == ExtractionStatus.CoherentMrz ? text : null;
    }

    private static OcrLayoutLine[]? FindAnchors(IReadOnlyList<OcrLayoutLine> lines)
    {
        var rows = lines.Where(line => line.Top is >= .48f and < 1 && line.Left >= 0 &&
                line.Width is >= .30f and <= 1 && line.Height is >= .01f and <= .12f &&
                line.Top + line.Height <= 1 && line.Left + line.Width <= 1)
            .Select(line => (Line: line, Text: Compact(line.Text)))
            .Where(row => row.Text.Length is >= 22 and <= 36 && row.Text.Count(character => character == '<') >= 2)
            .OrderBy(row => row.Line.Top).Take(4).ToArray();
        if (rows is not [var first, var second, var third] ||
            !IsDominicanAnchor(first.Text) || !second.Text.Take(6).All(char.IsAsciiDigit) ||
            !third.Text.Contains("<<", StringComparison.Ordinal) || !char.IsAsciiLetterUpper(third.Text[0]) ||
            !AreAligned(first.Line, second.Line) || !AreAligned(second.Line, third.Line))
        {
            return null;
        }

        return [first.Line, second.Line, third.Line];
    }

    private static bool IsDominicanAnchor(string row) =>
        row.AsSpan(2, 3).SequenceEqual("DOM") || row.AsSpan(2, 3).SequenceEqual("D0M");

    private static bool AreAligned(OcrLayoutLine upper, OcrLayoutLine lower) =>
        lower.Top - upper.Top is >= .02f and <= .17f &&
        lower.Top > upper.Top + upper.Height * .75f &&
        Math.Abs(upper.Left - lower.Left) <= .12f;

    private static SKRect Region(OcrLayoutLine[] rows, int index, float width, float height)
    {
        var row = rows[index];
        var top = Math.Max(0, row.Top - row.Height * .25f);
        var bottom = Math.Min(1, row.Top + row.Height * 1.25f);
        if (index > 0)
        {
            top = Math.Max(top, (rows[index - 1].Top + rows[index - 1].Height + row.Top) / 2f);
        }
        if (index < rows.Length - 1)
        {
            bottom = Math.Min(bottom, (row.Top + row.Height + rows[index + 1].Top) / 2f);
        }

        // OCR bounds can exclude trailing characters when Textract splits the printed row.
        return new SKRect(0, top * height, width, bottom * height);
    }

    private static float DeskewAngle(OcrLayoutLine row, float width, float height)
    {
        if (row.TopEdgeSlope is not { } slope || !float.IsFinite(slope))
        {
            return 0;
        }

        var angle = -MathF.Atan(slope * height / width) * (180f / MathF.PI);
        return MathF.Abs(angle) <= 12 ? angle : 0;
    }

    private static bool IsExactRow(string row) => row.Length == RowWidth &&
        row.All(character => char.IsAsciiLetterUpper(character) || char.IsAsciiDigit(character) || character == '<');

    private static string Compact(string text) => string.Concat(text.Where(character => !char.IsWhiteSpace(character)));
}
