namespace Commons.Application.Storage;

public sealed record CaptureObjectMetadata(long Length, string ETag, string? ExpiresAt);
