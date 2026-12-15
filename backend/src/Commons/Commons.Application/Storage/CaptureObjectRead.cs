namespace Commons.Application.Storage;

public sealed record CaptureObjectRead(Stream Content, long Length, string ContentType, DateTime? LastModified);
