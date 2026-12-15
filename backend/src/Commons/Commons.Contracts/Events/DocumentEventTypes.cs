namespace Commons.Contracts.Events;

public static class DocumentEventTypes
{
    public const string LegacyUploaded = "document.uploaded.v1";
    public const string LegacyExtracted = "document.extraction.v1";
    public const string Uploaded = "document.uploaded.v2";
    public const string PreviousExtracted = "document.extraction.v2";
    public const string PreviousValidated = "document.validation.v2";
    public const string Extracted = "document.extraction.v3";
    public const string Validated = "document.validation.v3";
    public const string SchemaVersion = "2.0";
}
