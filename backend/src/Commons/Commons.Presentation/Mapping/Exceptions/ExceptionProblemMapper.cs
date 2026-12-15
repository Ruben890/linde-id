using System.Data.Common;
using FluentValidation;
using Commons.Application.Exceptions.Persistence;
using Commons.Presentation.Mapping.Results;
using Commons.Contracts.Http;
using Microsoft.AspNetCore.Http;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace Commons.Presentation.Mapping.Exceptions;

public static class ExceptionProblemMapper
{
    public static IResult Map(Exception exception, HttpContext context)
    {
        if (exception is ValidationException validation)
        {
            // Do not expose AttemptedValue, CustomState, exception.Message or interpolated validator messages.
            var errors = validation.Errors.GroupBy(error => error.PropertyName)
                .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorCode).Distinct().ToArray());

            var code = ApiErrorCode.VALIDATION_FAILED.ToString();

            return HttpResults.ValidationProblem(errors, statusCode: StatusCodes.Status400BadRequest,
                title: code, type: $"urn:identity:problem:{code}", extensions: new Dictionary<string, object?>
                {
                    ["code"] = code,
                    ["correlationId"] = context.Items[ApiProtocol.CorrelationItem],
                    ["retryable"] = false
                });
        }

        if (exception is ConcurrencyConflictException)
        {
            return ResultHttpMapper.Problem(context, 409, ApiErrorCode.VERSION_CONFLICT.ToString());
        }

        if (exception is BadHttpRequestException badRequest)
        {
            return ResultHttpMapper.Problem(context, badRequest.StatusCode, ApiErrorCode.INVALID_REQUEST.ToString());
        }

        if (exception is DbException or TimeoutException || exception.InnerException is DbException or TimeoutException)
        {
            return ResultHttpMapper.Problem(context, 503, ApiErrorCode.PERSISTENCE_UNAVAILABLE.ToString(), retryable: true);
        }

        return ResultHttpMapper.Problem(context, 500, ApiErrorCode.UNEXPECTED_ERROR.ToString());
    }
}
