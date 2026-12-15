namespace Commons.Application.Interfaces.Results;

public interface IResultContract
{
    int StatusCode { get; }
    bool IsSuccess { get; }
    string? Code { get; }
    bool Retryable { get; }
}
