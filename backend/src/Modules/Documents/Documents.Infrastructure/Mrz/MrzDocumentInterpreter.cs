using Commons.Contracts.Documents.Enums;
using MRZCodeParser;
using Documents.Application.DTOs.Documents;
using Documents.Application.Interfaces;
using Documents.Domain.Enums;
using Documents.Infrastructure.Mrz.Interfaces;

namespace Documents.Infrastructure.Mrz;

public sealed class MrzDocumentInterpreter(IEnumerable<IMrzNationalIdProfile> profiles,
    IEnumerable<IMrzPassportProfile>? passportProfiles = null) : IDocumentTextProfile
{
    private readonly IReadOnlyDictionary<string, IMrzNationalIdProfile> nationalIds =
        profiles.ToDictionary(profile => profile.Country, StringComparer.Ordinal);

    private readonly IReadOnlyDictionary<string, IMrzPassportProfile> passports =
        (passportProfiles ?? []).ToDictionary(profile => profile.Country, StringComparer.Ordinal);

    public ExtractedDocument Interpret(string text)
    {
        if (text.Length > 16384)
        {
            return new();
        }
        var lines = text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim()).ToArray();
        ExtractedDocument? result = null;
        ExtractedDocument? reviewCandidate = null;
        var invalidCandidates = 0;
        var checksumMismatch = false;
        for (var index = 0; index < lines.Length; index++)
        {
            var count = lines[index].Length == 44 ? 2 : 3;
            if (index + count > lines.Length)
            {
                continue;
            }
            var candidate = lines.Skip(index).Take(count).ToArray();
            var complete = (count == 2 && candidate.All(line => line.Length == 44) && candidate[0][0] == 'P') ||
                (count == 3 && candidate.All(line => line.Length == 30) && candidate[0][0] == 'I');
            if (!complete || !candidate.All(line => line.All(value => char.IsAsciiLetterUpper(value) || char.IsAsciiDigit(value) || value == '<')))
            {
                continue;
            }
            if (!MrzChecksum.Valid(candidate))
            {
                checksumMismatch = true;
                invalidCandidates++;
                if (invalidCandidates == 1 && count == 3 &&
                    nationalIds.TryGetValue(candidate[0][2..5], out var profile) &&
                    profile.AllowsIssuerReviewAfterCompositeMismatch &&
                    MrzChecksum.FailsOnlyTd1Composite(candidate[0], candidate[1]))
                {
                    reviewCandidate = Parse(candidate, requiresIssuerReview: true);
                }
                continue;
            }
            var parsed = Parse(candidate);
            if (parsed.Status != ExtractionStatus.CoherentMrz)
            {
                continue;
            }
            // Multiple MRZs are ambiguous; do not choose a person's data arbitrarily.
            if (result is not null)
            {
                return new() { Reason = DocumentFailureReason.DOCUMENT_AMBIGUOUS };
            }
            result = parsed;
        }
        if (result is not null)
        {
            return reviewCandidate is { RequiresIssuerReviewForCompositeMismatch: true }
                ? new() { Reason = DocumentFailureReason.DOCUMENT_AMBIGUOUS }
                : result;
        }
        if (checksumMismatch)
        {
            return invalidCandidates == 1 && reviewCandidate is { RequiresIssuerReviewForCompositeMismatch: true }
                ? reviewCandidate
                : new() { Reason = DocumentFailureReason.MRZ_CHECKSUM_MISMATCH };
        }
        return new()
        {
            Reason = lines.Any(line => line.Count(character => character == '<') >= 3)
                ? DocumentFailureReason.MRZ_UNREADABLE : null
        };
    }

    private ExtractedDocument Parse(string[] lines, bool requiresIssuerReview = false)
    {
        try
        {
            var parsed = MrzCode.Parse(string.Join('\n', lines));
            var country = parsed[FieldType.CountryCode];
            if (country.Length != 3 || !country.All(char.IsAsciiLetterUpper))
            {
                return new();
            }
            var kind = DocumentKind.Unknown;
            IMrzNationalIdProfile? profile = null;
            if (parsed.Type == CodeType.TD3 && lines[0][0] == 'P')
            {
                kind = DocumentKind.Passport;
            }
            else if (parsed.Type == CodeType.TD1 && lines[0][0] == 'I' && nationalIds.TryGetValue(country, out profile))
            {
                kind = DocumentKind.NationalId;
            }
            if (kind == DocumentKind.Unknown)
            {
                return new();
            }
            return new ExtractedDocument
            {
                Status = requiresIssuerReview ? ExtractionStatus.Inconclusive : ExtractionStatus.CoherentMrz,
                Reason = requiresIssuerReview ? DocumentFailureReason.MRZ_CHECKSUM_MISMATCH : null,
                RequiresIssuerReviewForCompositeMismatch = requiresIssuerReview,
                Kind = kind,
                Country = country,
                DocumentNumber = parsed[FieldType.DocumentNumber],
                Names = lines.Length == 3 ? lines[2] : lines[0][5..],
                Nationality = parsed[FieldType.Nationality],
                FrontTag = kind == DocumentKind.Passport ? passports.GetValueOrDefault(country)?.FrontTag : null,
                Side = kind == DocumentKind.Passport ? DocumentSide.Front : DocumentSide.Back,
                NationalIdentifier = profile?.ReadNationalIdentifier(lines, parsed[FieldType.DocumentNumber]),
                BirthDateCode = lines.Length == 3 ? lines[1][..6] : lines[1][13..19],
                ExpiryDateCode = lines.Length == 3 ? lines[1][8..14] : lines[1][21..27]
            };
        }
        catch (MrzCodeException) { return new(); }
    }

}
