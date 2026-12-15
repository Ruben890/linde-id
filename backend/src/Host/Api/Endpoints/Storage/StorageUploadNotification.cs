namespace LindeId.Api.Endpoints.Storage;

internal sealed record StorageUploadNotification(Guid Id, string Bucket, string Key);
