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

internal sealed class DominicanChecksumReread(IDocumentInterpreter interpreter,
    ILogger<DominicanChecksumReread>? logger = null, DominicanTd1LineReread? separateLines = null) : IChecksumRereadProfile
{
    private const int RowWidth = 30;

    public async Task<string?> TryReadAsync(IReadOnlyList<OcrLayoutLine> lines, IOcrLayoutReader provider,
        byte[] image, CancellationToken cancellationToken)
    {
        var blocks = FindBlocks(lines, allowMisreadIssuer: true).Take(2).ToArray();
        if (blocks.Length != 1)
        {
            logger?.LogInformation("ocr.td1.checksum_reread.no_unique_block {BlockCount}", blocks.Length);
            return null;
        }

        var block = blocks[0];
        var first = block.Rows[0];
        var second = block.Rows[1];
        logger?.LogInformation("ocr.td1.checks document={DocumentValid} birth={BirthValid} expiry={ExpiryValid} composite={CompositeValid}",
            MrzChecksum.ValidTd1Number(first), MrzChecksum.Matches(second[..6], second[6]),
            MrzChecksum.Matches(second[8..14], second[14]), MrzChecksum.ValidTd1Composite(first, second));

        var sourceRows = lines.Skip(block.Start).Take(3).ToArray();
        if (sourceRows.Any(row => !(row.Left >= 0 && row.Top >= 0 && row.Width > 0 && row.Height > 0 &&
            row.Left + row.Width <= 1 && row.Top + row.Height <= 1)) ||
            sourceRows[0].Top >= sourceRows[1].Top || sourceRows[1].Top >= sourceRows[2].Top)
        {
            logger?.LogInformation("ocr.td1.checksum_reread.invalid_geometry");
            return null;
        }

        using var source = new OcrImage(image);
        var width = source.Bounds.Width;
        var height = source.Bounds.Height;
        var region = new SKRect(
            Math.Max(0, sourceRows.Min(row => row.Left) - .04f) * width,
            Math.Max(0, sourceRows[0].Top - .035f) * height,
            Math.Min(1, sourceRows.Max(row => row.Left + row.Width) + .04f) * width,
            Math.Min(1, sourceRows.Max(row => row.Top + row.Height) + .035f) * height);
        var isDominican = first.AsSpan(2, 3).SequenceEqual("DOM");
        var onlyComposite = MrzChecksum.ValidTd1Number(first) && MrzChecksum.Matches(second[..6], second[6]) &&
            MrzChecksum.Matches(second[8..14], second[14]) && !MrzChecksum.ValidTd1Composite(first, second);
        var allowIssuerReview = first.AsSpan(2, 3).SequenceEqual("D0M") &&
            DominicanLegacyBackLayoutEvidence.Matches(lines);
        string? recovered = null;
        if (onlyComposite && separateLines is not null)
        {
            logger?.LogInformation("ocr.td1.checksum_reread.line_crops {IssuerAlreadyConfirmed}", isDominican);
            recovered = await separateLines.ReadAnchoredRowsAsync(sourceRows, provider, source, cancellationToken);
        }

        if (recovered is null && isDominican && onlyComposite)
        {
            recovered = await ReadSecondRowAsync(source, sourceRows, provider, block.Rows, cancellationToken);
        }
        recovered ??= await ReadCropAsync(source, region, provider, block.Rows, false,
            allowIssuerReview, cancellationToken);
        if (recovered is null || interpreter.Interpret(recovered).RequiresIssuerReviewForCompositeMismatch)
        {
            var dataRegion = new SKRect(region.Left, region.Top, region.Right, sourceRows[2].Top * height);
            recovered = await ReadCropAsync(source, dataRegion, provider, block.Rows, true,
                allowIssuerReview, cancellationToken) ?? recovered;
        }

        if (recovered is null && isDominican && onlyComposite && second[27..29] == "<<")
        {
            recovered = await ReadCompositeDigitAsync(source, sourceRows[1], provider, block.Rows, cancellationToken);
        }

        var result = recovered is null ? null : interpreter.Interpret(recovered);
        logger?.LogInformation("ocr.td1.checksum_reread.finished {Recovered} issuer_review={IssuerReview}",
            result?.Status == ExtractionStatus.CoherentMrz, result?.RequiresIssuerReviewForCompositeMismatch == true);
        return recovered;
    }

    private async Task<string?> ReadCropAsync(OcrImage source, SKRect region, IOcrLayoutReader provider,
        string[] original, bool enhanceContrast, bool allowIssuerReview, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var crop = source.Crop(region, 1.6f, enhanceContrast: enhanceContrast);
        try
        {
            var reread = await provider.ReadLayoutAsync(crop, cancellationToken);
            if (reread is null)
            {
                return null;
            }

            return enhanceContrast
                ? ConfirmDataRows(original, reread, allowIssuerReview)
                : Confirm(original, reread, allowIssuerReview);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(crop);
        }
    }

    private async Task<string?> ReadSecondRowAsync(OcrImage source, OcrLayoutLine[] rows,
        IOcrLayoutReader provider, string[] original, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var row = rows[1];
        var width = source.Bounds.Width;
        var height = source.Bounds.Height;
        var region = new SKRect(
            Math.Max(0, row.Left - .035f) * width,
            Math.Max(rows[0].Top + rows[0].Height, row.Top - .20f * row.Height) * height,
            Math.Min(1, row.Left + row.Width + .035f) * width,
            Math.Min(rows[2].Top, row.Top + 1.20f * row.Height) * height);
        if (region.Width < 1 || region.Height < 1)
        {
            return null;
        }

        var crop = source.Crop(region, 2.25f, enhanceContrast: true);
        try
        {
            var reread = await provider.ReadLayoutAsync(crop, cancellationToken);
            var confirmed = reread is null ? null : ConfirmSecondRow(original, reread);
            logger?.LogInformation("ocr.td1.composite_row_reread.finished {Recovered}", confirmed is not null);
            return confirmed;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(crop);
        }
    }

    internal string? ConfirmSecondRow(string[] original, IReadOnlyList<OcrLayoutLine> reread)
    {
        var rows = reread.Select(line => Compact(line.Text)).Where(IsTd1Row).Take(2).ToArray();
        if (rows.Length != 1 || !char.IsAsciiDigit(rows[0][^1]) ||
            !rows[0].AsSpan(0, RowWidth - 1).SequenceEqual(original[1].AsSpan(0, RowWidth - 1)))
        {
            return null;
        }

        return ConfirmDataChange(original, [original[0], rows[0], original[2]]);
    }

    private async Task<string?> ReadCompositeDigitAsync(OcrImage source, OcrLayoutLine row,
        IOcrLayoutReader provider, string[] original, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var width = source.Bounds.Width;
        var height = source.Bounds.Height;
        var right = row.Left + row.Width;
        var cell = row.Width / RowWidth;
        var slope = row.TopEdgeSlope is { } edge && float.IsFinite(edge) ? edge : 0f;
        var rightTop = row.Top + Math.Max(0, slope) * row.Width;
        var region = new SKRect(
            (right - 1.5f * cell) * width,
            Math.Max(0, rightTop - .12f * row.Height) * height,
            Math.Min(1, right + .2f * cell) * width,
            Math.Min(1, rightTop + 1.12f * row.Height) * height);
        if (region.Height < 1 || region.Width < 1)
        {
            return null;
        }

        var crop = source.Crop(region, 3f, enhanceContrast: true);
        try
        {
            var reread = await provider.ReadLayoutAsync(crop, cancellationToken);
            return reread is null ? null : ConfirmCompositeDigit(original, reread);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(crop);
        }
    }

    internal string? ConfirmCompositeDigit(string[] original, IReadOnlyList<OcrLayoutLine> reread)
    {
        if (reread.Count != 1)
        {
            return null;
        }

        var observed = Compact(reread[0].Text).TrimStart('<');
        if (observed.Length != 1 || !char.IsAsciiDigit(observed[0]))
        {
            return null;
        }

        return ConfirmDataChange(original, [original[0], original[1][..^1] + observed, original[2]]);
    }

    internal string? Confirm(string[] original, IReadOnlyList<OcrLayoutLine> reread, bool allowIssuerReview = false)
    {
        var blocks = FindBlocks(reread).Take(2).ToArray();
        if (blocks.Length != 1)
        {
            return null;
        }

        var rows = blocks[0].Rows;
        return original[2] == rows[2] ? ConfirmDataChange(original, rows, allowIssuerReview) : null;
    }

    internal string? ConfirmDataRows(string[] original, IReadOnlyList<OcrLayoutLine> reread,
        bool allowIssuerReview = false)
    {
        var rows = reread.Select(line => Compact(line.Text)).Where(IsTd1Row).Take(3).ToArray();
        if (rows.Length != 2 || !IsDominicanIssuer(rows[0].AsSpan(2, 3), allowMisreadIssuer: false))
        {
            return null;
        }

        return ConfirmDataChange(original, [rows[0], rows[1], original[2]], allowIssuerReview);
    }

    private string? ConfirmDataChange(string[] original, string[] rows, bool allowIssuerReview = false)
    {
        if (!original[0].AsSpan(0, 2).SequenceEqual(rows[0].AsSpan(0, 2)))
        {
            return null;
        }

        // The country is outside the checksum. The independent read must confirm DOM.
        var changes = original[0][5..].Zip(rows[0][5..]).Count(pair => pair.First != pair.Second) +
            original[1].Zip(rows[1]).Count(pair => pair.First != pair.Second);
        var confirmsIssuer = original[0].AsSpan(2, 3).SequenceEqual("D0M") &&
            rows[0].AsSpan(2, 3).SequenceEqual("DOM");
        if (changes != 1 && (changes != 0 || !confirmsIssuer))
        {
            return null;
        }

        var candidate = string.Join('\n', rows);
        var interpreted = interpreter.Interpret(candidate);
        if (interpreted.Status == ExtractionStatus.CoherentMrz)
        {
            return candidate;
        }

        return allowIssuerReview && changes == 0 && confirmsIssuer &&
            interpreted.RequiresIssuerReviewForCompositeMismatch ? candidate : null;
    }

    private static IEnumerable<(int Start, string[] Rows)> FindBlocks(IReadOnlyList<OcrLayoutLine> lines,
        bool allowMisreadIssuer = false)
    {
        var rows = lines.Select(line => Compact(line.Text)).ToArray();
        for (var index = 0; index + 2 < rows.Length; index++)
        {
            var first = rows[index];
            if (first.Length != RowWidth || first[0] != 'I' ||
                !IsDominicanIssuer(first.AsSpan(2, 3), allowMisreadIssuer))
            {
                continue;
            }

            var block = rows.AsSpan(index, 3).ToArray();
            if (block.All(IsTd1Row) && char.IsAsciiLetterUpper(block[2][0]))
            {
                yield return (index, block);
            }
        }
    }

    private static string Compact(string text) =>
        string.Concat(text.Where(character => !char.IsWhiteSpace(character)));

    private static bool IsTd1Row(string row) => row.Length == RowWidth &&
        row.All(character => char.IsAsciiLetterUpper(character) || char.IsAsciiDigit(character) || character == '<');

    private static bool IsDominicanIssuer(ReadOnlySpan<char> issuer, bool allowMisreadIssuer) =>
        issuer.SequenceEqual("DOM") || (allowMisreadIssuer && issuer.SequenceEqual("D0M"));
}
