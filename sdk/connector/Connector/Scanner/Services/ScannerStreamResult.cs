using Microsoft.AspNetCore.Http;
using System.Threading.RateLimiting;

namespace LindeId.Connector.Scanner.Services;

internal sealed class ScannerStreamResult(HttpResponseMessage response, CancellationTokenSource deadline, RateLimitLease lease) : IResult
{
    public async Task ExecuteAsync(HttpContext context)
    {
        using (response)
        using (deadline)
        using (lease)
        {
            context.Response.StatusCode = (int)response.StatusCode;
            context.Response.ContentType = "text/event-stream";
            context.Response.Headers.CacheControl = "no-store";
            try
            {
                await using var source = await response.Content.ReadAsStreamAsync(deadline.Token);
                var buffer = new byte[8192];
                int count;
                while ((count = await source.ReadAsync(buffer, deadline.Token)) > 0)
                {
                    await context.Response.Body.WriteAsync(buffer.AsMemory(0, count), deadline.Token);
                    await context.Response.Body.FlushAsync(deadline.Token);
                }
            }
            catch (Exception exception) when (exception is OperationCanceledException or IOException or HttpRequestException)
            {
                // El SDK reanuda con Last-Event-ID. No repetir mensajes ni transformar errores en éxito.
                context.Abort();
            }
        }
    }
}
