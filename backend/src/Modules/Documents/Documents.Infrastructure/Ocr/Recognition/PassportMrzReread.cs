using System.Security.Cryptography;
using Commons.Contracts.Documents.Enums;
using Commons.Infrastructure.Ocr.Interfaces;
using Commons.Infrastructure.Ocr.Models;
using Documents.Application.Interfaces;
using Documents.Application.DTOs.Events;
using Documents.Domain.Enums;
using Documents.Infrastructure.Ocr.Images;
using SkiaSharp;
using Microsoft.Extensions.Logging;

namespace Documents.Infrastructure.Ocr.Recognition;

internal static class PassportMrzReread
{
    private const float DefaultDeskewDegrees = -3.9f;
    private const int LineLength = 44;
    private const int MinimumPartialLength = 36;

    public static async Task<string?> TryReadAsync(IReadOnlyList<OcrLayoutLine> lines, IOcrLayoutReader reader,
        IDocumentInterpreter interpreter, byte[] image, CancellationToken deadline, CancellationToken cancellationToken, ILogger logger, DocumentWorkItem? work = null)
    {
        var ordered = lines.OrderBy(line => line.Top).ToArray();
        var candidates = ordered.Zip(ordered.Skip(1))
            .Where(pair => IsPartialBlock(pair.First, pair.Second))
            .Take(2).ToArray();
        if (candidates.Length > 1)
        {
            return null;
        }

        using var source = new OcrImage(image);
        var width = source.Bounds.Width;
        var height = source.Bounds.Height;
        // Include the bottom edge and allow room for a page photographed at an angle.
        var region = new SKRect(0, .54f * height, width, height);
        if (candidates.Length == 1)
        {
            var (first, second) = candidates[0];
            region.Top = (first.Top - .05f) * height;
            region.Bottom = (second.Top + second.Height + .05f) * height;
        }
        try
        {
            var reread = await ReadCropAsync(source, region, reader, interpreter, false, logger, deadline, work);
            if (candidates.Length == 1)
            {
                return reread is null ? null : Confirm(candidates[0].First.Text, candidates[0].Second.Text, reread,
                    interpreter);
            }

            var result = reread is null ? null : ReadCompletePassport(reread, interpreter);
            if (result is not null || deadline.IsCancellationRequested)
            {
                return result;
            }

            var header = FindHeader(reread);
            var secondRow = region;
            if (header is not null)
            {
                // Keep the full width. Start near the bottom of the detected header and retain the page edge.
                secondRow.Top = region.Top + Math.Max(0, header.Top + header.Height * .75f - .03f) * region.Height;
            }

            float? rotation = null;
            if (header is null)
            {
                var measuredRotation = MeasureRotation(lines, width, height);
                rotation = measuredRotation ?? DefaultDeskewDegrees;
                secondRow = measuredRotation is not null
                    ? new SKRect(0, .682f * height, width, .959f * height)
                    : new SKRect(.006f * width, .682f * height, .982f * width, .944f * height);
            }

            var enhanced = await ReadCropAsync(source, secondRow, reader, interpreter, header is not null,
                logger, deadline, work, header?.Text, rotation);
            return enhanced is null ? null : ReadCompletePassport(enhanced, interpreter, header?.Text);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogInformation("ocr.operation passport_reread_timeout AwsTextract");
            return null;
        }
    }

    private static async Task<IReadOnlyList<OcrLayoutLine>?> ReadCropAsync(OcrImage source, SKRect region,
        IOcrLayoutReader reader, IDocumentInterpreter interpreter, bool enhanceContrast, ILogger logger,
        CancellationToken deadline, DocumentWorkItem? work, string? originalHeader = null, float? rotation = null)
    {
        var crop = rotation is { } angle
            ? source.Crop(region, rotationDegrees: angle, grayscale: true)
            : source.Crop(region, scale: 2f, enhanceContrast: enhanceContrast);
        try
        {
            var reread = await reader.ReadLayoutAsync(crop, deadline);
            var normalized = reread is null ? string.Empty : JoinRows(reread);
            var result = interpreter.Interpret(normalized);
            var candidateCount = CloudOcrDiagnostics.CountMrzCandidates(normalized);
            var checksumPassed = result.Status == ExtractionStatus.CoherentMrz && result.Kind == DocumentKind.Passport ||
                (originalHeader is not null && reread is not null &&
                    ReadCompletePassport(reread, interpreter, originalHeader) is not null);
            logger.LogInformation(
                "ocr.operation {ocr.event} {ocr.provider} {ocr.enhanced_contrast} {ocr.deskewed} {ocr.available} {ocr.mrz_lines} {ocr.checksum_passed} {document.failure_reason} {verification.id} {capture.id} {correlation.id}",
                "passport.reread", "AwsTextract", enhanceContrast, rotation is not null, reread is not null, candidateCount, checksumPassed,
                checksumPassed ? null : (result.Reason ?? DocumentFailureReason.DOCUMENT_UNREADABLE).ToString(),
                work?.VerificationId.ToString("D"), work?.CaptureId.ToString("D"), work?.CorrelationId.ToString("D"));
            return reread;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(crop);
        }
    }

    internal static string? Confirm(string first, string second, IReadOnlyList<OcrLayoutLine> reread,
        IDocumentInterpreter interpreter)
    {
        var lines = OrderedRows(reread);
        lines = FindPassportRows(lines) ?? lines;
        if (!MrzLineReader.HasShape(lines) || lines.Length != 2 ||
            !MatchesOriginal(first, second, lines))
        {
            return null;
        }

        NormalizeNationality(lines);
        var text = string.Join('\n', lines);
        var document = interpreter.Interpret(text);
        return document.Status == ExtractionStatus.CoherentMrz && document.Kind == DocumentKind.Passport
            ? text
            : null;
    }

    internal static string? ReadCompletePassport(IReadOnlyList<OcrLayoutLine> reread, IDocumentInterpreter interpreter,
        string? originalHeader = null)
    {
        var text = JoinRows(reread);
        var document = interpreter.Interpret(text);
        if (document.Status == ExtractionStatus.CoherentMrz && document.Kind == DocumentKind.Passport)
        {
            return originalHeader is null || text.Split('\n').Contains(Compact(originalHeader)) ? text : null;
        }

        if (originalHeader is null || reread.Count != 1)
        {
            return null;
        }

        var rows = new[] { Compact(originalHeader), Compact(reread[0].Text) };
        if (!MrzLineReader.HasShape(rows))
        {
            return null;
        }

        NormalizeNationality(rows);
        text = string.Join('\n', rows);
        document = interpreter.Interpret(text);
        return document.Status == ExtractionStatus.CoherentMrz && document.Kind == DocumentKind.Passport ? text : null;
    }

    private static OcrLayoutLine? FindHeader(IReadOnlyList<OcrLayoutLine>? rows)
    {
        var headers = rows?.Where(row =>
        {
            var text = Compact(row.Text);
            return text.Length == LineLength && text.StartsWith("P<", StringComparison.Ordinal) &&
                text.All(MrzLineReader.Alphabet.Contains) && text.Contains("<<", StringComparison.Ordinal) &&
                row.Top is >= 0 and < .85f && row.Height is > 0 and < .15f;
        }).Take(2).ToArray();
        return headers is { Length: 1 } ? headers[0] : null;
    }

    private static string JoinRows(IReadOnlyList<OcrLayoutLine> rows)
    {
        var lines = OrderedRows(rows);
        var candidates = FindPassportRows(lines);
        if (candidates is not null)
        {
            NormalizeNationality(candidates);
            return string.Join('\n', candidates);
        }
        return string.Join('\n', lines);
    }

    private static string[] OrderedRows(IReadOnlyList<OcrLayoutLine> rows) =>
        rows.OrderBy(line => line.Top).Select(line => CompactRow(line.Text)).ToArray();

    private static string[]? FindPassportRows(string[] lines)
    {
        var candidates = lines.Where(line => line.Length == LineLength &&
            line.Contains("<<", StringComparison.Ordinal) && line.All(MrzLineReader.Alphabet.Contains)).ToArray();
        return candidates is [var header, _] && header.StartsWith("P<", StringComparison.Ordinal)
            ? candidates
            : null;
    }

    internal static void NormalizeNationality(string[] lines)
    {
        if (lines.Length != 2 || !MrzLineReader.HasShape(lines) ||
            !lines[0].StartsWith('P'))
        {
            return;
        }

        var issuer = lines[0].Substring(2, 3);
        var nationality = lines[1].Substring(10, 3);
        // This alphabetic slot is outside the TD3 checksums. Correct a single zero
        // only if the letter reading is corroborated by the printed issuer code.
        if (issuer.All(char.IsAsciiLetterUpper) && nationality.Count(c => c == '0') == 1 &&
            nationality.Replace('0', 'O') == issuer)
        {
            lines[1] = lines[1][..10] + issuer + lines[1][13..];
        }
    }

    internal static float? MeasureRotation(IReadOnlyList<OcrLayoutLine> lines, float width, float height)
    {
        var reference = lines.Where(line => line.Top >= .54f && line.Width >= .4f && line.TopEdgeSlope.HasValue)
            .Where(line =>
            {
                var text = Compact(line.Text);
                return text.Length is >= 36 and <= 48 && text.Count(c => c == '<') >= 2 &&
                    text.All(MrzLineReader.Alphabet.Contains);
            })
            .MaxBy(line => line.Width);
        if (reference?.TopEdgeSlope is not { } slope)
        {
            return null;
        }

        var angle = -MathF.Atan(slope * height / width) * (180f / MathF.PI);
        return float.IsFinite(angle) && MathF.Abs(angle) <= 12 ? MathF.Round(angle, 2) : null;
    }

    private static string CompactRow(string value)
    {
        var row = Compact(value);
        // Textract can repeat trailing fillers. Never truncate letters or numeric fields.
        return row.Length is > LineLength and <= LineLength + 4 &&
            row.StartsWith("P<", StringComparison.Ordinal) && row[LineLength..].All(c => c == '<')
            ? row[..LineLength]
            : row;
    }

    private static bool IsPartialBlock(OcrLayoutLine first, OcrLayoutLine second)
    {
        var header = Compact(first.Text);
        var data = Compact(second.Text);
        return header.Length is >= MinimumPartialLength and <= LineLength &&
            data.Length is >= MinimumPartialLength and <= LineLength &&
            (header.Length == LineLength || data.Length == LineLength) &&
            header[0] == 'P' &&
            header[2..5].All(char.IsAsciiLetterUpper) && header.Contains("<<", StringComparison.Ordinal) &&
            data.Take(9).Any(char.IsAsciiDigit) && header.All(MrzLineReader.Alphabet.Contains) &&
            data.All(MrzLineReader.Alphabet.Contains) &&
            first.Top is >= 0.4f and < 1f && second.Top > first.Top && second.Top - first.Top < .15f &&
            first.Left is >= 0 and < 1 && second.Left is >= 0 and < 1 &&
            Math.Abs(first.Left - second.Left) < .08f && first.Width > 0 && second.Width > 0 &&
            first.Height > 0 && second.Height > 0;
    }

    private static bool MatchesOriginal(string first, string second, string[] lines)
    {
        var header = Compact(first);
        var data = Compact(second);
        return (lines[0] == header || lines[1] == data) &&
            lines[0].StartsWith(header, StringComparison.Ordinal) &&
            lines[1].StartsWith(data, StringComparison.Ordinal);
    }

    private static string Compact(string text) => string.Concat(text.Where(character => !char.IsWhiteSpace(character)));
}
