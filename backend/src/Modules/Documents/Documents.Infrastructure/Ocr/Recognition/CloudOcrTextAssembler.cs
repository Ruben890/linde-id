using Commons.Contracts.Documents.Enums;
using Commons.Infrastructure.Ocr.Interfaces;
using Commons.Infrastructure.Ocr.Models;
using Documents.Application.Interfaces;
using Documents.Application.DTOs.Events;
using Documents.Domain.Enums;
using Documents.Infrastructure.Ocr.Interfaces;
using Documents.Infrastructure.Ocr.Images;
using Documents.Infrastructure.Ocr.Models;
using SkiaSharp;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;

namespace Documents.Infrastructure.Ocr.Recognition;

internal sealed class CloudOcrTextAssembler(IDocumentInterpreter interpreter, IEnumerable<ISpatialPrintedProfile> profiles,
    IEnumerable<IChecksumRereadProfile>? checksumProfiles = null, IEnumerable<ITd1PartialRereadProfile>? partialProfiles = null,
    IEnumerable<ITd1LineRereadProfile>? lineProfiles = null)
{
    private readonly ITd1PartialRereadProfile[] partialRereads = partialProfiles?.ToArray() ?? [];

    public async Task<string?> ReadAsync(IReadOnlyList<OcrLayoutLine>? lines, IOcrLayoutReader provider,
        byte[] image, CancellationToken deadline, CancellationToken cancellationToken, DocumentKind expectedKind, ILogger logger, DocumentWorkItem? work = null)
    {
        var text = Assemble(lines);
        if (lines is null || text is null)
        {
            return text;
        }

        var outcome = interpreter.Interpret(text);
        if (expectedKind == DocumentKind.Passport && outcome.Status == ExtractionStatus.Inconclusive &&
            outcome.Reason is null or DocumentFailureReason.DOCUMENT_UNREADABLE or DocumentFailureReason.MRZ_UNREADABLE)
        {
            return await PassportMrzReread.TryReadAsync(lines, provider, interpreter, image, deadline,
                cancellationToken, logger, work) ?? text;
        }

        if (expectedKind == DocumentKind.NationalId && outcome.Reason == DocumentFailureReason.MRZ_CHECKSUM_MISMATCH)
        {
            return await RereadChecksumAsync(lines, provider, image, text, deadline, cancellationToken);
        }

        if (outcome.Reason != DocumentFailureReason.MRZ_UNREADABLE)
        {
            return text;
        }

        if (expectedKind == DocumentKind.NationalId)
        {
            try
            {
                foreach (var profile in lineProfiles ?? [])
                {
                    var recovered = await profile.TryReadAsync(lines, provider, image, deadline);
                    if (recovered is not null)
                    {
                        return recovered;
                    }
                }
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return text;
            }
        }

        var candidates = FindExtraFillerBlocks(lines).Take(2).ToArray();
        var issuerCandidates = FindIssuerRereadBlocks(lines).Take(2).ToArray();
        if (candidates.Length + issuerCandidates.Length == 0)
        {
            return await RereadPartialTd1Async(lines, provider, image, text, deadline, cancellationToken);
        }
        if (candidates.Length + issuerCandidates.Length != 1)
        {
            return text;
        }

        var start = issuerCandidates.Length == 1 ? issuerCandidates[0] : candidates[0];
        var rows = lines.Skip(start).Take(3).ToArray();
        var rereadIssuer = HasUnreadableIssuer(CompactLine(rows[0].Text));
        var extraSecondLineDigits = HasExtraSecondLineDigits(CompactLine(rows[1].Text));
        using var source = new OcrImage(image);
        var width = source.Bounds.Width;
        var height = source.Bounds.Height;
        var occupied = new SKRect(rows.Min(row => row.Left) * width, rows.Min(row => row.Top) * height,
            rows.Max(row => row.Left + row.Width) * width, rows.Max(row => row.Top + row.Height) * height);
        var lower = new SKRect(.018f * width, .64f * height, .97f * width, .98f * height);
        var region = lower.Contains(occupied)
            ? lower
            : new SKRect(occupied.Left - .025f * width, occupied.Top - .035f * height,
                occupied.Right + .04f * width, occupied.Bottom + .035f * height);
        var widerRegion = new SKRect(.01f * width, occupied.Top - .05f * height,
            .99f * width, occupied.Bottom + .05f * height);
        if (extraSecondLineDigits)
        {
            widerRegion = new SKRect(.01f * width, occupied.Top - .06f * height,
                .99f * width, occupied.Bottom + .06f * height);
        }
        try
        {
            var candidate = await ReadConfirmedCropAsync(source, widerRegion, provider, lines, start, rereadIssuer,
                deadline, extraSecondLineDigits);
            if (!rereadIssuer && !extraSecondLineDigits && candidate is null)
            {
                candidate = await ReadConfirmedCropAsync(source, region, provider, lines, start, rereadIssuer,
                    deadline);
            }
            return candidate ?? text;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return text;
        }
    }

    private async Task<string> RereadChecksumAsync(IReadOnlyList<OcrLayoutLine> lines, IOcrLayoutReader provider,
        byte[] image, string original, CancellationToken deadline, CancellationToken cancellationToken)
    {
        try
        {
            foreach (var profile in checksumProfiles ?? [])
            {
                var recovered = await profile.TryReadAsync(lines, provider, image, deadline);
                if (recovered is not null)
                {
                    return recovered;
                }
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return original;
        }

        return original;
    }

    private async Task<string?> ReadConfirmedCropAsync(OcrImage source, SKRect region, IOcrLayoutReader provider,
        IReadOnlyList<OcrLayoutLine> original, int start, bool rereadIssuer, CancellationToken deadline,
        bool extraSecondLineDigits = false)
    {
        deadline.ThrowIfCancellationRequested();
        var angle = rereadIssuer ? 2f : -2f;
        if (extraSecondLineDigits)
        {
            angle = 4f;
        }
        var crop = source.Crop(region, extraSecondLineDigits ? 1.6f : 1.35f, rotationDegrees: angle);
        try
        {
            var reread = await provider.ReadLayoutAsync(crop, deadline);
            if (reread is null)
            {
                return null;
            }

            return rereadIssuer
                ? RecoverConfirmedIssuer(original, start, reread)
                : RecoverConfirmedFiller(original, start, reread);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(crop);
        }
    }

    private async Task<string> RereadPartialTd1Async(IReadOnlyList<OcrLayoutLine> lines, IOcrLayoutReader provider,
        byte[] image, string original, CancellationToken deadline, CancellationToken cancellationToken)
    {
        var firstPartial = FindPartialTd1Start(lines);
        if (firstPartial is null)
        {
            return original;
        }

        using var source = new OcrImage(image);
        var width = source.Bounds.Width;
        var height = source.Bounds.Height;
        var top = Math.Min(.61f, firstPartial.Top - .05f);
        var region = new SKRect(.01f * width, top * height, .99f * width, .99f * height);
        var header = CompactLine(firstPartial.Text);
        try
        {
            var recovered = await ReadPartialCropAsync(source, region, provider, header, 2f, deadline);
            return recovered ?? await ReadPartialCropAsync(source, region, provider, header, 0f, deadline) ?? original;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return original;
        }
    }

    private async Task<string?> ReadPartialCropAsync(OcrImage source, SKRect region,
        IOcrLayoutReader provider, string header, float rotation, CancellationToken deadline)
    {
        deadline.ThrowIfCancellationRequested();
        var crop = source.Crop(region, 1.35f, rotationDegrees: rotation);
        try
        {
            var reread = await provider.ReadLayoutAsync(crop, deadline);
            if (reread is null)
            {
                return null;
            }

            var complete = RecoverPartialTd1(header, reread);
            if (complete is not null || partialRereads.Length == 0)
            {
                return complete;
            }

            using var aligned = new OcrImage(crop);
            foreach (var profile in partialRereads)
            {
                var recovered = await profile.TryReadAsync(aligned, header, reread, provider, deadline);
                if (recovered is not null)
                {
                    return recovered;
                }
            }

            return null;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(crop);
        }
    }

    internal OcrLayoutLine? FindPartialTd1Start(IReadOnlyList<OcrLayoutLine> lines)
    {
        var partial = lines.Where(line => HasBounds(line) && line.Top > .55f && line.Text.Contains('<'))
            .Select(line => (Line: line, Text: CompactLine(line.Text)))
            .Where(row => row.Text.Length is >= 22 and <= 34 &&
                row.Text.Count(character => !MrzLineReader.Alphabet.Contains(character)) <= 2)
            .Take(4).ToArray();
        if (partial.Length is < 2 or > 3 || !partial[0].Text.StartsWith('I') ||
            !partial[0].Text.Skip(2).Take(3).All(char.IsAsciiLetterUpper) ||
            !partial[0].Text.All(MrzLineReader.Alphabet.Contains) ||
            partial[1].Line.Top <= partial[0].Line.Top)
        {
            return null;
        }

        var hasWideRow = partial.Any(row => row.Text.Length > 32);
        if (hasWideRow && (partial.Length != 3 ||
            !partialRereads.Any(profile => profile.AllowsWideRows(partial[0].Text.AsSpan(2, 3)))))
        {
            return null;
        }

        var hasUnreadableGlyphs = partial.Any(row => !row.Text.All(MrzLineReader.Alphabet.Contains));
        if (hasUnreadableGlyphs && partial.Length != 3)
        {
            return null;
        }

        if (partial.Length == 2 && partial.Any(row => row.Text.Length > 30))
        {
            return null;
        }

        if (partial.Length == 3 &&
            (!partial[1].Text.Take(6).All(char.IsAsciiDigit) ||
                !partial[2].Text.Contains("<<", StringComparison.Ordinal) ||
                !char.IsAsciiLetterUpper(partial[2].Text[0]) ||
                partial[2].Line.Top <= partial[1].Line.Top))
        {
            return null;
        }

        return partial[0].Line;
    }

    internal string? RecoverPartialTd1(string firstPartial, IReadOnlyList<OcrLayoutLine> reread)
    {
        var normalized = reread.Select(row => CompactMrzLine(row.Text)).ToArray();
        var blocks = FindMrzBlocks(normalized).Take(2).ToArray();
        if (blocks.Length != 1 || blocks[0].Count != 3 ||
            !normalized[blocks[0].Start]!.StartsWith(firstPartial[..5], StringComparison.Ordinal))
        {
            return null;
        }

        var candidate = Assemble(reread);
        return candidate is not null && interpreter.Interpret(candidate).Status == ExtractionStatus.CoherentMrz
            ? candidate
            : null;
    }

    internal string? RecoverConfirmedFiller(IReadOnlyList<OcrLayoutLine> original, int start,
        IReadOnlyList<OcrLayoutLine> reread)
    {
        var normalized = reread.Select(row => CompactMrzLine(row.Text)).ToArray();
        var blocks = FindMrzBlocks(normalized).Take(2).ToArray();
        if (blocks.Length != 1 || blocks[0].Count != 3)
        {
            return null;
        }

        var offset = blocks[0].Start;
        var first = CompactMrzLine(original[start].Text);
        var second = CompactLine(original[start + 1].Text);
        var third = CompactLine(original[start + 2].Text);
        if (first is null || normalized[offset + 1] is not { } rereadSecond ||
            normalized[offset + 2] is not { } rereadThird || first != normalized[offset] ||
            !MatchesConfirmedSecondLine(second, rereadSecond) ||
            third.Length != 31 || !third.EndsWith("<<<", StringComparison.Ordinal) || rereadThird != third[..^1])
        {
            return null;
        }

        var corrected = original.ToArray();
        if (HasExtraSecondLineDigits(second))
        {
            corrected[start + 1] = corrected[start + 1] with { Text = rereadSecond };
        }
        corrected[start + 2] = corrected[start + 2] with { Text = rereadThird };
        var result = Assemble(corrected);
        return result is not null && interpreter.Interpret(result).Status == ExtractionStatus.CoherentMrz ? result : null;
    }

    private static bool MatchesConfirmedSecondLine(string original, string reread)
    {
        if (HasExtraSecondLineDigits(original))
        {
            return NormalizeTd1Nationality(original[..30]) == NormalizeTd1Nationality(reread);
        }

        return original.Length == 30 && NormalizeTd1Nationality(original) == NormalizeTd1Nationality(reread);
    }

    private static bool HasExtraSecondLineDigits(string row) =>
        row.Length == 32 && char.IsAsciiDigit(row[30]) && char.IsAsciiDigit(row[31]);

    internal string? RecoverConfirmedIssuer(IReadOnlyList<OcrLayoutLine> original, int start,
        IReadOnlyList<OcrLayoutLine> reread)
    {
        var normalized = reread.Select(row => CompactMrzLine(row.Text)).ToArray();
        var blocks = FindMrzBlocks(normalized).Take(2).ToArray();
        if (blocks.Length != 1 || blocks[0].Count != 3)
        {
            return null;
        }

        var offset = blocks[0].Start;
        var first = CompactMrzLine(original[start].Text);
        var repaired = normalized[offset]!;
        if (first is null || !HasUnreadableIssuer(first) || first[..2] != repaired[..2] ||
            first[5..] != repaired[5..] ||
            CompactMrzLine(original[start + 1].Text) is not { } second ||
            NormalizeTd1Nationality(second) != NormalizeTd1Nationality(normalized[offset + 1]!) ||
            !MatchesThirdLine(CompactLine(original[start + 2].Text), normalized[offset + 2]!))
        {
            return null;
        }

        for (var index = 2; index < 5; index++)
        {
            if (!char.IsAsciiLetterUpper(repaired[index]) ||
                (char.IsAsciiLetterUpper(first[index]) && first[index] != repaired[index]))
            {
                return null;
            }
        }

        var corrected = original.ToArray();
        corrected[start] = corrected[start] with { Text = repaired };
        corrected[start + 2] = corrected[start + 2] with { Text = normalized[offset + 2]! };
        var result = Assemble(corrected);
        return result is not null && interpreter.Interpret(result).Status == ExtractionStatus.CoherentMrz ? result : null;
    }

    private static bool MatchesThirdLine(string original, string reread) =>
        original == reread ||
        (original.Length == 31 && original.EndsWith("<<<", StringComparison.Ordinal) && original[..^1] == reread);

    private static IEnumerable<int> FindIssuerRereadBlocks(IReadOnlyList<OcrLayoutLine> lines)
    {
        var normalized = lines.Select(line => CompactMrzLine(line.Text)).ToArray();
        return FindMrzBlocks(normalized)
            .Where(block => block.Count == 3 && HasUnreadableIssuer(normalized[block.Start]!) &&
                lines.Skip(block.Start).Take(3).All(HasBounds))
            .Select(block => block.Start);
    }

    private static bool HasUnreadableIssuer(string line) =>
        line.Length == 30 && line.Skip(2).Take(3).Count(char.IsAsciiDigit) == 1 &&
        line.Skip(2).Take(3).Count(char.IsAsciiLetterUpper) == 2;

    public string? Assemble(IReadOnlyList<OcrLayoutLine>? lines)
    {
        if (lines is null)
        {
            return null;
        }

        var original = string.Join('\n', lines.Select(line => line.Text));
        if (original.Length > 16384)
        {
            return original;
        }

        var result = interpreter.Interpret(original);
        if (result.Status == ExtractionStatus.CoherentText && result.PrintedNames is null)
        {
            return AssemblePrinted(lines, original);
        }

        if (result.Status != ExtractionStatus.Inconclusive || result.Reason == DocumentFailureReason.DOCUMENT_AMBIGUOUS)
        {
            return original;
        }

        var normalized = lines.Select(line => CompactMrzLine(line.Text)).ToArray();
        var blocks = FindMrzBlocks(normalized).Take(2).ToArray();
        if (blocks.Length == 1)
        {
            var (start, count) = blocks[0];
            if (count == 3 && normalized[start + 1] is { } second)
            {
                normalized[start + 1] = NormalizeTd1Nationality(second);
            }
            var mrz = string.Join('\n', lines.Select((line, index) =>
                index >= start && index < start + count ? normalized[index] : line.Text));
            var parsed = interpreter.Interpret(mrz);
            if (parsed.Status == ExtractionStatus.CoherentMrz || parsed.Reason == DocumentFailureReason.MRZ_CHECKSUM_MISMATCH)
            {
                return mrz;
            }
        }

        return AssemblePrinted(lines, original);
    }

    private string AssemblePrinted(IReadOnlyList<OcrLayoutLine> lines, string original)
    {
        var spatial = lines.Where(HasBounds).Select(line => new OcrLine(line.Text,
            SKRect.Create(line.Left, line.Top, line.Width, line.Height))).ToArray();
        var candidates = profiles.Where(profile => profile.CanRead(original))
            .Select(profile => (Profile: profile, Text: profile.ReadText(spatial)))
            .Where(candidate => candidate.Profile.IsConsistent(original, candidate.Text) &&
                candidate.Profile.Interpret(candidate.Text).Status == ExtractionStatus.CoherentText)
            .Take(2).ToArray();
        return candidates.Length == 1 ? candidates[0].Text : original;
    }

    private static IEnumerable<(int Start, int Count)> FindMrzBlocks(string?[] lines)
    {
        for (var index = 0; index < lines.Length; index++)
        {
            var first = lines[index];
            var count = first switch
            {
                { Length: 30 } when first[0] == 'I' => 3,
                { Length: 44 } when first[0] == 'P' => 2,
                _ => 0
            };
            if (count == 0 || index + count > lines.Length)
            {
                continue;
            }

            var rows = lines.AsSpan(index, count).ToArray();
            if (rows.All(row => row?.Length == first!.Length) &&
                rows.Any(row => row!.Count(character => character == '<') >= 2))
            {
                yield return (index, count);
            }
        }
    }

    private static string? CompactMrzLine(string text)
    {
        var compact = CompactLine(text);
        return compact.Length is 30 or 44 && compact.All(MrzLineReader.Alphabet.Contains) ? compact : null;
    }

    private static string CompactLine(string text) =>
        string.Concat(text.Where(character => !char.IsWhiteSpace(character)));

    private static IEnumerable<int> FindExtraFillerBlocks(IReadOnlyList<OcrLayoutLine> lines)
    {
        for (var index = 0; index + 2 < lines.Count; index++)
        {
            var first = CompactLine(lines[index].Text);
            var second = CompactLine(lines[index + 1].Text);
            var third = CompactLine(lines[index + 2].Text);
            if (first.Length == 30 && first.StartsWith('I') &&
                (second.Length == 30 || HasExtraSecondLineDigits(second) && !HasUnreadableIssuer(first)) &&
                third.Length == 31 && third.EndsWith("<<<", StringComparison.Ordinal) &&
                first.All(MrzLineReader.Alphabet.Contains) && second.All(MrzLineReader.Alphabet.Contains) &&
                third.All(MrzLineReader.Alphabet.Contains) && lines.Skip(index).Take(3).All(HasBounds))
            {
                yield return index;
            }
        }
    }

    private static string NormalizeTd1Nationality(string row)
    {
        // Nationality is alphabetic and outside the TD1 composite checksum.
        // Keep every numeric field and printed check digit unchanged.
        const int nationality = 15;
        var code = row.Substring(nationality, 3);
        if (code[1] != '0' || !char.IsAsciiLetterUpper(code[0]) || !char.IsAsciiLetterUpper(code[2]))
        {
            return row;
        }

        return row[..nationality] + code.Replace('0', 'O') + row[(nationality + 3)..];
    }

    private static bool HasBounds(OcrLayoutLine line) =>
        line.Left is >= 0 and <= 1 && line.Top is >= 0 and <= 1 &&
        line.Width is > 0 and <= 1 && line.Height is > 0 and <= 1;
}
