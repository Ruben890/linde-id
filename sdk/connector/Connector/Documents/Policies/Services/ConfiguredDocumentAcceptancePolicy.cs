using Commons.Contracts.Connector.V1;
using LindeId.Connector.Abstractions;
using LindeId.Connector.Documents.DTOs;
using LindeId.Connector.Documents.Policies.Configuration;
using LindeId.Connector.Documents.Policies.DTOs;
using LindeId.Connector.Documents.Policies.Enums;
using LindeId.Connector.Documents.ValueObjects;

namespace LindeId.Connector.Documents.Policies.Services;

/// <summary>Evalúa la política tipada de documentos, tags y expiración con un reloj inyectable.</summary>
public sealed class ConfiguredDocumentAcceptancePolicy : IDocumentAcceptancePolicy
{
    private readonly HashSet<DocumentType> types;
    private readonly HashSet<DocumentTagId> tags;
    private readonly int? maximumDaysExpired;
    private readonly DateOnly? earliestExpiration;
    private readonly DateOnly? latestExpiration;
    private readonly TimeProvider clock;
    private readonly DocumentTagSelection? selection;

    /// <summary>Evalúa la política tipada de documentos, tags y expiración con un reloj inyectable.</summary>
    public ConfiguredDocumentAcceptancePolicy(DocumentAcceptanceOptions options, TimeProvider clock)
        : this(options, clock, null)
    {
    }

    internal ConfiguredDocumentAcceptancePolicy(DocumentAcceptanceOptions options, TimeProvider clock,
        DocumentTagSelection? selection)
    {
        this.selection = selection;
        ArgumentNullException.ThrowIfNull(options);
        if (options.AllowedTypes is null || options.AllowedTags is null || options.AllowedTags.Count > 64 ||
            options.AllowedTypes.Any(type => !Enum.IsDefined(type) || type == DocumentType.Unspecified) ||
            options.AllowedTags.Any(tag => tag is null) || options.MaximumDaysExpired is < 0 or > 36500 ||
            options.EarliestExpiration > options.LatestExpiration)
        {
            throw new ArgumentException("Invalid document acceptance policy.");
        }
        types = [.. options.AllowedTypes];
        tags = [.. options.AllowedTags];
        maximumDaysExpired = options.MaximumDaysExpired;
        earliestExpiration = options.EarliestExpiration;
        latestExpiration = options.LatestExpiration;
        this.clock = clock;
    }

    /// <summary>Recibe DocumentScannedEvent y cancelación; devuelve decisión y motivo tipados sin modificar OCR.</summary>
    public ValueTask<DocumentAcceptanceResult> EvaluateAsync(DocumentScannedEvent document, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var result = Evaluate(document);
        return ValueTask.FromResult(result);
    }

    private DocumentAcceptanceResult Evaluate(DocumentScannedEvent document)
    {
        if (document.DocumentType == DocumentType.Unspecified)
        {
            return new(DocumentAcceptanceDecision.NotAccepted, DocumentAcceptanceReason.UnknownClassification);
        }

        if (types.Count > 0 && !types.Contains(document.DocumentType))
        {
            return new(DocumentAcceptanceDecision.NotAccepted, DocumentAcceptanceReason.TypeNotAllowed);
        }

        if (tags.Count > 0 && document.Tags.Count == 0)
        {
            return new(DocumentAcceptanceDecision.NotAccepted, DocumentAcceptanceReason.UnknownClassification);
        }

        if (tags.Count > 0 && !document.Tags.Any(tag => MatchesTag(tag, document)))
        {
            return new(DocumentAcceptanceDecision.NotAccepted, DocumentAcceptanceReason.TagNotAllowed);
        }

        var expiration = document.Identity.ExpiresAt;
        if ((maximumDaysExpired.HasValue || earliestExpiration.HasValue || latestExpiration.HasValue) && !expiration.HasValue)
        {
            return new(DocumentAcceptanceDecision.NotAccepted, DocumentAcceptanceReason.MissingExpiration);
        }

        if (expiration.HasValue && (expiration < earliestExpiration || expiration > latestExpiration))
        {
            return new(DocumentAcceptanceDecision.NotAccepted, DocumentAcceptanceReason.ExpirationOutOfRange);
        }

        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        if (maximumDaysExpired.HasValue && expiration.HasValue && today.DayNumber - expiration.Value.DayNumber > maximumDaysExpired.Value)
        {
            return new(DocumentAcceptanceDecision.NotAccepted, DocumentAcceptanceReason.ExpiredBeyondAllowance);
        }
        return new(DocumentAcceptanceDecision.Accepted, DocumentAcceptanceReason.Allowed);
    }

    private bool MatchesTag(DocumentTagId tag, DocumentScannedEvent document)
    {
        if (!tags.Contains(tag))
        {
            return false;
        }
        return selection is null || selection.Matches(tag, document);
    }
}
