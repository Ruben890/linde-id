using Commons.Contracts.Documents.Enums;

namespace Documents.Application.DTOs.Documents;

// OCR text is transient personal data. Do not generate a ToString that exposes it.
public sealed class DocumentTextReadResult(string text, DocumentFailureReason? failureReason = null,
    DocumentLayoutTags? layout = null, bool hasLegacyBackLayout = false)
{
    public string Text { get; } = text;
    public DocumentFailureReason? FailureReason { get; } = failureReason;
    public DocumentLayoutTags? Layout { get; } = layout;
    public bool HasLegacyBackLayout { get; } = hasLegacyBackLayout;
}
