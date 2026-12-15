using System.Net.Http.Headers;
using LindeId.Connector.Contracts.Http.Documents;
using System.Text.Json;
using LindeId.Connector.Scanner.Configuration;
using LindeId.Connector.Scanner.DTOs;
using LindeId.Connector.Scanner.Enums;
using LindeId.Connector.Scanner.Interfaces;
using LindeId.Connector.Scanner.Validation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using System.Threading.RateLimiting;
using Microsoft.Extensions.DependencyInjection;

namespace LindeId.Connector.Scanner.Services;

internal sealed class LindeIdScannerService(IHttpClientFactory clients, ScannerHttpOptions options,
    LindeIdScannerHooks hooks, IAuthorizationService authorization, IAntiforgery antiforgery,
    IEnumerable<IScannerDocumentCatalog> catalogs,
    [FromKeyedServices(ScannerRoutes.ClientName)] ConcurrencyLimiter limiter) : ILindeIdScannerService
{
    public async Task<IResult> ExecuteAsync(HttpContext context, ScannerOperation operation, Guid? verificationId = null)
    {
        context.Response.Headers.CacheControl = "no-store";
        var correlationId = Guid.TryParse(context.Request.Headers["X-Correlation-Id"], out var suppliedCorrelation)
            && suppliedCorrelation != Guid.Empty ? suppliedCorrelation : Guid.NewGuid();
        context.Response.Headers["X-Correlation-Id"] = correlationId.ToString("D");
        var lease = limiter.AttemptAcquire();
        if (!lease.IsAcquired)
        {
            lease.Dispose();
            return Problem(context, 429, ScannerHttpError.SCANNER_CAPACITY_EXCEEDED);
        }
        var deadline = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
        deadline.CancelAfter(TimeSpan.FromSeconds(operation == ScannerOperation.ReadEvents ? options.EventsTimeoutSeconds : options.RequestTimeoutSeconds));
        HttpResponseMessage? response = null;
        var streaming = false;
        try
        {
            if (!Enum.IsDefined(operation) ||
                operation is not (ScannerOperation.CreateSession or ScannerOperation.RedeemPairing) && (verificationId is null || verificationId == Guid.Empty) ||
                context.Request.Method != (ScannerRoutes.IsGet(operation) ? "GET" : "POST") || context.Request.QueryString.HasValue)
            {
                return Problem(context, 400, ScannerHttpError.INVALID_REQUEST);
            }
            var hookContext = new ScannerHookContext(operation, verificationId, context.User);
            var privileged = ScannerRoutes.UsesApiKey(operation);
            if (privileged && (!(await authorization.AuthorizeAsync(context.User, null, options.AuthorizationPolicy)).Succeeded ||
                !await hooks.AuthorizeAsync(hookContext, deadline.Token)))
            {
                return Problem(context, 403, ScannerHttpError.SCANNER_ACCESS_DENIED);
            }
            if (privileged)
            {
                await antiforgery.ValidateRequestAsync(context);
            }
            var bearer = context.Request.Headers.Authorization.ToString();
            if (!privileged && operation != ScannerOperation.RedeemPairing &&
                (!bearer.StartsWith("Bearer ", StringComparison.Ordinal) || bearer.Length != 71 || !bearer.AsSpan(7).ToArray().All(char.IsAsciiHexDigit)))
            {
                return Problem(context, 401, ScannerHttpError.SCANNER_AUTH_REQUIRED);
            }
            var key = context.Request.Headers["Idempotency-Key"].ToString();
            if (!ScannerRoutes.IsGet(operation) && operation != ScannerOperation.SelectDocument &&
                (key.Length is < 1 or > 128 || key.Any(character => character is < '!' or > '~')))
            {
                return Problem(context, 400, ScannerHttpError.INVALID_IDEMPOTENCY_KEY);
            }
            var bytes = await ReadBoundedAsync(context.Request.Body, 16384, deadline.Token);
            if (bytes is null)
            {
                return Problem(context, 413, ScannerHttpError.REQUEST_TOO_LARGE);
            }
            if (ScannerRoutes.IsGet(operation) && bytes.Length != 0)
            {
                return Problem(context, 400, ScannerHttpError.INVALID_REQUEST);
            }
            if (bytes.Length > 0)
            {
                if (!context.Request.HasJsonContentType())
                {
                    return Problem(context, 415, ScannerHttpError.JSON_REQUIRED);
                }
                using var body = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 16 });
                if (body.RootElement.ValueKind != JsonValueKind.Object)
                {
                    return Problem(context, 400, ScannerHttpError.INVALID_REQUEST);
                }
                if (operation is ScannerOperation.SelectDocument or ScannerOperation.IssueToken or ScannerOperation.IssuePairing &&
                    !ScannerRequestRules.IsValidProfile(body.RootElement, operation == ScannerOperation.SelectDocument))
                {
                    return Problem(context, 400, ScannerHttpError.DOCUMENT_TYPE_DISABLED);
                }
            }
            else if (operation == ScannerOperation.SelectDocument)
            {
                return Problem(context, 400, ScannerHttpError.DOCUMENT_TYPE_REQUIRED);
            }
            if (privileged)
            {
                await hooks.BeforeAsync(hookContext, deadline.Token);
            }
            using var request = new HttpRequestMessage(ScannerRoutes.IsGet(operation) ? HttpMethod.Get : HttpMethod.Post,
                $"{options.ApiVersion}/{ScannerRoutes.Path(operation, verificationId)}");
            if (privileged)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("ApiKey", options.ApiKey);
            }
            else if (operation != ScannerOperation.RedeemPairing)
            {
                request.Headers.Authorization = AuthenticationHeaderValue.Parse(bearer);
            }
            if (key.Length > 0)
            {
                request.Headers.Add("Idempotency-Key", key);
            }
            request.Headers.Add("X-Correlation-Id", correlationId.ToString("D"));
            foreach (var name in new[] { "If-Match", "Last-Event-ID" })
            {
                var value = context.Request.Headers[name].ToString();
                if (value.Length > 128 || value.Any(character => character is < ' ' or > '~'))
                {
                    return Problem(context, 400, ScannerHttpError.INVALID_REQUEST);
                }
                if (value.Length > 0)
                {
                    request.Headers.TryAddWithoutValidation(name, value);
                }
            }
            if (bytes.Length > 0)
            {
                request.Content = new ByteArrayContent(bytes);
                request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
            }
            response = await clients.CreateClient(ScannerRoutes.ClientName).SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
            if ((int)response.StatusCode is >= 300 and < 400)
            {
                return Problem(context, 502, ScannerHttpError.INVALID_GATEWAY_RESPONSE);
            }
            if (operation == ScannerOperation.ReadEvents && response.IsSuccessStatusCode)
            {
                if (response.Content.Headers.ContentType?.MediaType != "text/event-stream")
                {
                    return Problem(context, 502, ScannerHttpError.INVALID_GATEWAY_RESPONSE);
                }
                streaming = true;
                return new ScannerStreamResult(response, deadline, lease);
            }
            await using var source = await response.Content.ReadAsStreamAsync(deadline.Token);
            var output = await ReadBoundedAsync(source, 65536, deadline.Token);
            if (output is null)
            {
                return Problem(context, 502, ScannerHttpError.INVALID_GATEWAY_RESPONSE);
            }
            var media = response.Content.Headers.ContentType?.MediaType;
            if (media is not ("application/json" or "application/problem+json"))
            {
                return Problem(context, 502, ScannerHttpError.INVALID_GATEWAY_RESPONSE);
            }
            using var result = JsonDocument.Parse(output, new JsonDocumentOptions { MaxDepth = 32 });
            if (response.IsSuccessStatusCode)
            {
                if (operation == ScannerOperation.ReadDocumentTags)
                {
                    return await ReadDocumentTagsAsync(context, verificationId!.Value, deadline.Token);
                }
                if (operation is ScannerOperation.IssueToken or ScannerOperation.IssuePairing or ScannerOperation.RedeemPairing &&
                    (!result.RootElement.TryGetProperty("value", out var grant) || grant.ValueKind != JsonValueKind.Object ||
                    !ScannerRequestRules.IsValidProfile(grant, false)))
                {
                    return Problem(context, 400, ScannerHttpError.DOCUMENT_TYPE_DISABLED);
                }
                if (operation == ScannerOperation.CreateSession && result.RootElement.TryGetProperty("value", out var snapshot) &&
                    snapshot.TryGetProperty("verificationId", out var id) && id.TryGetGuid(out var created))
                {
                    hookContext = hookContext with { VerificationId = created };
                }
                if (privileged)
                {
                    await hooks.AfterAsync(hookContext, deadline.Token);
                }
            }
            foreach (var name in new[] { "ETag", "X-Correlation-Id", "Retry-After" })
            {
                if (response.Headers.TryGetValues(name, out var values))
                {
                    context.Response.Headers[name] = string.Join(",", values);
                }
            }
            return new ScannerBufferedResult(output, media, (int)response.StatusCode);
        }
        catch (JsonException)
        {
            return response is null ? Problem(context, 400, ScannerHttpError.INVALID_JSON) : Problem(context, 502, ScannerHttpError.INVALID_GATEWAY_RESPONSE);
        }
        catch (AntiforgeryValidationException)
        {
            return Problem(context, 400, ScannerHttpError.CSRF_REQUIRED);
        }
        catch (OperationCanceledException)
        {
            return Problem(context, 504, ScannerHttpError.SCANNER_TIMEOUT);
        }
        catch (HttpRequestException)
        {
            return Problem(context, 503, ScannerHttpError.GATEWAY_UNAVAILABLE);
        }
        catch (Exception)
        {
            return Problem(context, 500, ScannerHttpError.SCANNER_REQUEST_FAILED);
        }
        finally
        {
            if (!streaming)
            {
                response?.Dispose();
                deadline.Dispose();
                lease.Dispose();
            }
        }
    }

    private static IResult Problem(HttpContext context, int status, ScannerHttpError code) => Results.Problem(statusCode: status,
        title: code.ToString(), extensions: new Dictionary<string, object?>
        {
            ["code"] = code.ToString(),
            ["correlationId"] = context.Response.Headers["X-Correlation-Id"].ToString()
        });

    private async Task<IResult> ReadDocumentTagsAsync(HttpContext context, Guid verificationId, CancellationToken token)
    {
        // The session Bearer has already been validated. Also require ownership by this company's API key.
        using var ownership = new HttpRequestMessage(HttpMethod.Get, $"{options.ApiVersion}/verifications/{verificationId:D}");
        ownership.Headers.Authorization = new AuthenticationHeaderValue("ApiKey", options.ApiKey);
        ownership.Headers.TryAddWithoutValidation("X-Correlation-Id", context.Response.Headers["X-Correlation-Id"].ToString());
        using var response = await clients.CreateClient(ScannerRoutes.ClientName).SendAsync(ownership, HttpCompletionOption.ResponseHeadersRead, token);
        if (!response.IsSuccessStatusCode)
        {
            return (int)response.StatusCode is 401 or 403 or 404
                ? Problem(context, 403, ScannerHttpError.SCANNER_ACCESS_DENIED)
                : Problem(context, 503, ScannerHttpError.GATEWAY_UNAVAILABLE);
        }
        var entries = catalogs.SingleOrDefault()?.GetSupportedDocuments();
        if (entries is null || entries.Count is < 1 or > 64 || entries.Any(entry =>
            entry.Side is not (DocumentTagSide.Front or DocumentTagSide.Back)))
        {
            return Problem(context, 503, ScannerHttpError.DOCUMENT_CATALOG_UNAVAILABLE);
        }
        return Results.Ok(new { value = entries });
    }

    private static async Task<byte[]?> ReadBoundedAsync(Stream stream, int maximum, CancellationToken cancellation)
    {
        var buffer = new byte[maximum + 1];
        var count = await stream.ReadAtLeastAsync(buffer, maximum + 1, throwOnEndOfStream: false, cancellation);
        return count > maximum ? null : buffer[..count];
    }
}
