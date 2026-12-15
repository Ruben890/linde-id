using Commons.Contracts.Http;
using System.Text.Json;
using System.Globalization;
using System.Net.ServerSentEvents;
using Verification.Application.DTOs.Events;
using Microsoft.AspNetCore.Http.Features;
using Verification.Application.Interfaces.Events;
using System.Text.Json.Serialization;

namespace LindeId.Api.Streaming;

public sealed class SessionEventStream(Guid tenantId, Guid verificationId, long after, DateTimeOffset expiresAt,
    IProgressReader reader, Func<CancellationToken, Task<bool>> authorize, TimeProvider clock) : IResult
{
    private static readonly JsonSerializerOptions ProgressJson = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    private static readonly SemaphoreSlim Connections = new(4, 4);

    public async Task ExecuteAsync(HttpContext context)
    {
        if (!await Connections.WaitAsync(0, context.RequestAborted))
        {
            await Commons.Presentation.Mapping.Results.ResultHttpMapper.Problem(context, 429, ApiErrorCode.REQUEST_LIMIT_REACHED.ToString(), retryable: true).ExecuteAsync(context);
            return;
        }
        try
        {
            context.Response.ContentType = "text/event-stream";
            context.Response.Headers.CacheControl = "no-store";
            context.Response.Headers["X-Accel-Buffering"] = "no";
            context.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();
            var deadline = clock.GetUtcNow().AddSeconds(30);
            var cursor = after;
            while (!context.RequestAborted.IsCancellationRequested && clock.GetUtcNow() < deadline && clock.GetUtcNow() < expiresAt)
            {
                if (!await authorize(context.RequestAborted))
                {
                    break;
                }
                var events = await reader.ReadAsync(tenantId, verificationId, cursor, context.RequestAborted);
                await SseFormatter.WriteAsync(FormatEvents(events), context.Response.Body, context.RequestAborted);
                if (events.Count > 0)
                {
                    cursor = events[^1].Sequence;
                }
                // SseItem has no comment field. Keep the contracted heartbeat as a comment, not an event.
                await context.Response.WriteAsync(": heartbeat\n\n", context.RequestAborted);
                await context.Response.Body.FlushAsync(context.RequestAborted);
                if (events.Count < 100)
                {
                    await Task.Delay(1000, context.RequestAborted);
                }
            }
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
        }
        catch (Exception)
        {
            // A stream cannot change status after headers. Close it; the client reauthenticates and replays.
            context.Abort();
        }
        finally
        {
            Connections.Release();
        }
    }

    private static async IAsyncEnumerable<SseItem<string>> FormatEvents(IReadOnlyList<SessionProgress> events)
    {
        foreach (var progress in events)
        {
            yield return new SseItem<string>(JsonSerializer.Serialize(progress, ProgressJson), progress.EventType)
            {
                EventId = progress.Sequence.ToString(CultureInfo.InvariantCulture)
            };
        }
        await Task.CompletedTask;
    }

}
