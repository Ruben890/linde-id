using Documents.Application.DTOs.Events;
using Documents.Domain.Enums;

namespace Documents.Application.DTOs.Documents;

public sealed record DocumentInput(DocumentWorkItem Event, string Snapshot, long Length, string Sha256,
    DocumentSide Side = DocumentSide.Unknown, DocumentKind ExpectedKind = DocumentKind.NationalId,
    string? ExpectedNumberHash = null, string? ObservedTag = null);
