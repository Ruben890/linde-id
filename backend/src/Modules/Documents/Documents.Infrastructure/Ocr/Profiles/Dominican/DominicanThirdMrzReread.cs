using System.Security.Cryptography;
using Commons.Infrastructure.Ocr.Interfaces;
using Commons.Infrastructure.Ocr.Models;
using Documents.Application.Interfaces;
using Documents.Domain.Enums;
using Documents.Infrastructure.Mrz;
using Documents.Infrastructure.Ocr.Images;
using Documents.Infrastructure.Ocr.Interfaces;
using Microsoft.Extensions.Logging;
using SkiaSharp;

namespace Documents.Infrastructure.Ocr.Profiles.Dominican;

internal sealed class DominicanThirdMrzReread(IDocumentInterpreter interpreter, ILogger<DominicanThirdMrzReread>? logger = null) : ITd1PartialRereadProfile
{
    public bool AllowsWideRows(ReadOnlySpan<char> issuer) => issuer.SequenceEqual("DOM");

    public async Task<string?> TryReadAsync(OcrImage source, string header, IReadOnlyList<OcrLayoutLine> lines,
        IOcrLayoutReader provider, CancellationToken token)
    {
        if (FindDataRows(header, lines) is not { } pair)
        {
            return null;
        }

        var (first, second) = pair;
        var pitch = second.Top - first.Top;
        var rowTop = second.Top + pitch;
        var width = source.Bounds.Width;
        var height = source.Bounds.Height;
        var region = new SKRect(
            Math.Max(0, Math.Min(first.Left, second.Left) - .04f) * width,
            Math.Max(second.Top + second.Height, rowTop - .20f * pitch) * height,
            Math.Min(1, Math.Max(first.Left + first.Width, second.Left + second.Width) + .04f) * width,
            Math.Min(1, rowTop + Math.Max(first.Height, second.Height) + .30f * pitch) * height);
        if (region.Width < 1 || region.Height < 1)
        {
            return null;
        }

        token.ThrowIfCancellationRequested();
        var crop = source.Crop(region, 1.8f, enhanceContrast: true);
        try
        {
            var reread = await provider.ReadLayoutAsync(crop, token);
            var recovered = reread is null ? null : Confirm(first.Text, second.Text, reread);
            logger?.LogInformation("ocr.td1.third_row_reread.finished {Recovered}", recovered is not null);
            return recovered;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(crop);
        }
    }

    internal string? Confirm(string first, string second, IReadOnlyList<OcrLayoutLine> reread)
    {
        if (!IsDominican(first) || !MrzChecksum.ValidTd1DataRows(first, second))
        {
            return null;
        }

        var candidates = reread.Select(line => Compact(line.Text))
            .Where(row => row.Length == 30 && char.IsAsciiLetterUpper(row[0]) &&
                row.Contains("<<", StringComparison.Ordinal) &&
                row.All(character => char.IsAsciiLetterUpper(character) || character == '<'))
            .Take(2).ToArray();
        if (candidates.Length != 1)
        {
            return null;
        }

        var result = string.Join('\n', first, second, candidates[0]);
        return interpreter.Interpret(result).Status == ExtractionStatus.CoherentMrz ? result : null;
    }

    private static (OcrLayoutLine First, OcrLayoutLine Second)? FindDataRows(string header,
        IReadOnlyList<OcrLayoutLine> lines)
    {
        if (!IsDominican(header))
        {
            return null;
        }

        var rows = lines.Select(line => line with { Text = Compact(line.Text) }).ToArray();
        var candidates = rows.Zip(rows.Skip(1))
            .Where(pair => IsDominican(pair.First.Text) && pair.First.Text.StartsWith(header[..5], StringComparison.Ordinal) &&
                MrzChecksum.ValidTd1DataRows(pair.First.Text, pair.Second.Text) &&
                HasBounds(pair.First) && HasBounds(pair.Second) &&
                pair.Second.Top - pair.First.Top is >= .01f and <= .25f &&
                Math.Abs(pair.First.Left - pair.Second.Left) <= .10f)
            .Take(2).ToArray();
        return candidates.Length == 1 ? candidates[0] : null;
    }

    private static bool IsDominican(string line) =>
        line.Length >= 5 && line[0] == 'I' && line.AsSpan(2, 3).SequenceEqual("DOM");

    private static bool HasBounds(OcrLayoutLine line) =>
        line.Left >= 0 && line.Top >= 0 && line.Width > 0 && line.Height > 0 &&
        line.Left + line.Width <= 1 && line.Top + line.Height <= 1;

    private static string Compact(string value) =>
        string.Concat(value.Where(character => !char.IsWhiteSpace(character)));
}
