namespace Verification.Application.Constants.Events;

public static class EventNames
{
    public const string LegacyUploaded = "document.uploaded.v1";
    public const string LegacyQuality = "document.quality.v1";
    public const string Uploaded = "document.uploaded.v2";
    public const string Quality = "document.quality.v2";
    public const string DocumentAttemptClosed = "verification.document_attempt_closed";
    public const string FaceRejected = "verification.face_rejected";
    public const string StateChanged = "verification.state_changed";
    public const string Processing = "verification.processing";
    public const string ActionRequired = "capture.action_required";
    public const string SchemaVersion = "2.0";
    public static bool IsUploaded(string type) => type is Uploaded or LegacyUploaded;

    public static bool IsQuality(string type) => type is Quality or LegacyQuality;

    public static bool IsSupported(string type, string version) =>
        (version == SchemaVersion && type is Uploaded or Quality) ||
        (version == "1.0" && type is LegacyUploaded or LegacyQuality);
}
