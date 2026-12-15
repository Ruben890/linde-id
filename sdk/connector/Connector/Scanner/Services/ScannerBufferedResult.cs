using Microsoft.AspNetCore.Http;

namespace LindeId.Connector.Scanner.Services;

internal sealed class ScannerBufferedResult(byte[] body, string contentType, int statusCode) : IResult
{
    public async Task ExecuteAsync(HttpContext context)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = contentType;
        context.Response.ContentLength = body.Length;
        await context.Response.Body.WriteAsync(body, context.RequestAborted);
    }
}
