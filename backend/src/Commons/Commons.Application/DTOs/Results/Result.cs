using System.Net;
using System.Text.Json.Serialization;
using Commons.Application.Interfaces.Results;

namespace Commons.Application.DTOs.Results;

// Adapted from the approved template: the service owns the HTTP outcome, without an ASP.NET dependency.
public sealed record Result<T> : IResultContract
{
    [JsonConstructor]
    public Result(T? value, int statusCode, string? code = null, bool retryable = false)
    {
        if (statusCode is not (>= 200 and <= 299) and not (>= 400 and <= 599))
        {
            throw new ArgumentOutOfRangeException(nameof(statusCode));
        }

        if (statusCode >= 400 && string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Error results require a stable code.", nameof(code));
        }

        Value = value;
        StatusCode = statusCode;
        Code = code;
        Retryable = retryable;
    }

    public T? Value { get; }
    public int StatusCode { get; }
    public string? Code { get; }
    public bool Retryable { get; }
    public bool IsSuccess => StatusCode is >= 200 and <= 299;

    public static Result<T> Success(T value, HttpStatusCode statusCode = HttpStatusCode.OK) =>
        new(value, (int)statusCode);

    public static Result<T> Failure(HttpStatusCode statusCode, string code, bool retryable = false)
    {
        if ((int)statusCode < 400)
        {
            throw new ArgumentOutOfRangeException(nameof(statusCode));
        }

        return new Result<T>(default, (int)statusCode, code, retryable);
    }
}
