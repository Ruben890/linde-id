using System.Collections.Frozen;
using Commons.Contracts.Connector.V1;
using LindeId.Connector.Contracts.Http.Documents;
using LindeId.Connector.Documents.DTOs;
using LindeId.Connector.Documents.Policies.Configuration;
using LindeId.Connector.Documents.ValueObjects;
using LindeId.Connector.Errors;
using LindeId.Connector.Scanner.Interfaces;

namespace LindeId.Connector.Documents.Policies.Services;

internal sealed class DocumentTagSelection(DocumentAcceptanceOptions options) : IScannerDocumentCatalog
{
    private readonly HashSet<string> requested = options.AllowedTags.Select(tag => tag.Value).ToHashSet(StringComparer.Ordinal);
    private readonly HashSet<DocumentType> types = [.. options.AllowedTypes];
    private FrozenDictionary<string, DocumentTagDefinition>? definitions;
    public IReadOnlyList<string> Ids { get; } = Array.AsReadOnly(options.AllowedTags.Select(tag => tag.Value).ToArray());

    public void Initialize(IReadOnlyList<DocumentTagDefinition> entries)
    {
        if (entries.Count != Ids.Count || entries.Any(entry => entry is null ||
            !requested.Contains(entry.Id) || entry.IssuingCountryAlpha3 is not { Length: 3 } ||
            !entry.IssuingCountryAlpha3.All(char.IsAsciiLetterUpper) || !Enum.IsDefined(entry.DocumentType) ||
            entry.DocumentType == DocumentType.Unspecified || !Enum.IsDefined(entry.Side) || types.Count > 0 && !types.Contains(entry.DocumentType)) ||
            entries.Select(entry => entry.Id).Distinct(StringComparer.Ordinal).Count() != entries.Count)
        {
            throw new ConnectorConfigurationException("Document tag catalog conflicts with the configured policy.");
        }
        Volatile.Write(ref definitions, entries.ToFrozenDictionary(entry => entry.Id, StringComparer.Ordinal));
    }

    public bool Matches(DocumentTagId tag, DocumentScannedEvent document)
    {
        var snapshot = Volatile.Read(ref definitions);
        return snapshot is not null && snapshot.TryGetValue(tag.Value, out var entry) &&
            entry.IssuingCountryAlpha3 == document.IssuingCountryAlpha3 && entry.DocumentType == document.DocumentType;
    }

    public IReadOnlyList<DocumentTagDefinition>? GetSupportedDocuments()
    {
        var snapshot = Volatile.Read(ref definitions);
        return snapshot is null ? null : Array.AsReadOnly(snapshot.Values.OrderBy(entry => entry.Id, StringComparer.Ordinal).ToArray());
    }
}
