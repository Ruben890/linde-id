using Commons.Contracts.Http;
using System.Net;
using System.Text.Json;
using Commons.Application.DTOs.Results;
using Commons.Presentation.Filters.Exceptions;
using Commons.Presentation.Filters.Results;
using Verification.Application.Interfaces.Storage;
namespace LindeId.Api.Endpoints.Storage;

public static class StorageUploadEndpoints
{
    private static readonly JsonSerializerOptions ProviderJson = new(JsonSerializerDefaults.Web);

    public static void MapStorageUploadEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/internal/storage/s3", HandleAsync).AllowAnonymous()
            .AddEndpointFilter<ExceptionEndpointFilter>().AddEndpointFilter<ResultEndpointFilter>();
    }

    private static async Task<object> HandleAsync(HttpContext context, IUploadNotificationQueue queue)
    {
        var provided = context.Request.Headers["X-Webhook-Key"].ToString();
        if (!queue.IsAuthorized(provided))
        {
            return Result<bool>.Failure(HttpStatusCode.Unauthorized, ApiErrorCode.UNAUTHENTICATED.ToString());
        }
        var buffer = new byte[65537];
        var used = 0;
        while (used < buffer.Length)
        {
            var read = await context.Request.Body.ReadAsync(buffer.AsMemory(used), context.RequestAborted);
            if (read == 0)
            {
                break;
            }
            used += read;
        }
        if (used > 65536)
        {
            return Result<bool>.Failure(HttpStatusCode.RequestEntityTooLarge, ApiErrorCode.INVALID_REQUEST.ToString());
        }
        try
        {
            var upload = JsonSerializer.Deserialize<StorageUploadNotification>(buffer.AsSpan(0, used), ProviderJson);
            if (upload is null)
            {
                return Result<bool>.Failure(HttpStatusCode.BadRequest, ApiErrorCode.INVALID_REQUEST.ToString());
            }

            await queue.EnqueueAsync(upload.Id, upload.Bucket, upload.Key, context.RequestAborted);
            return Result<bool>.Success(true, HttpStatusCode.Accepted);
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException)
        {
            return Result<bool>.Failure(HttpStatusCode.BadRequest, ApiErrorCode.INVALID_REQUEST.ToString());
        }
    }
}
