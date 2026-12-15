using System.Net;
using System.Security.Cryptography;
using System.Text;
using Commons.Application.DTOs.Results;
using Commons.Contracts.Connector.V1;
using Commons.Contracts.Http;
using ConnectorGateway.Application.Configuration;
using ConnectorGateway.Application.DTOs;
using ConnectorGateway.Application.Interfaces;
using FluentValidation;

namespace ConnectorGateway.Infrastructure.Delivery.Services;

public sealed class ObservationIngress(DocumentDispatchOptions options, IDocumentDispatchQueue queue,
    IDocumentObservationQueries queries, IValidator<DocumentScanned> validator) : IObservationIngress
{
    public bool IsAuthorized(string key) => key.Length is >= 32 and <= 256 && options.WorkerKeySha256.Length == 64 &&
        CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(key)), Convert.FromHexString(options.WorkerKeySha256));

    public Result<ObservationReceipt> Unauthorized() =>
        Result<ObservationReceipt>.Failure(HttpStatusCode.Unauthorized, ApiErrorCode.UNAUTHENTICATED.ToString());

    public Result<ObservationReceipt> InvalidRequest() =>
        Result<ObservationReceipt>.Failure(HttpStatusCode.BadRequest, ApiErrorCode.INVALID_REQUEST.ToString());

    public async Task<Result<ObservationReceipt>> SubmitAsync(DocumentScanned document, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(document, cancellationToken);
        if (!await queries.IsObservationCurrentAsync(document, cancellationToken))
        {
            return Result<ObservationReceipt>.Failure(HttpStatusCode.Conflict, ApiErrorCode.VERSION_CONFLICT.ToString());
        }
        return queue.Enqueue(document);
    }

    public Result<ObservationReceipt> Find(Guid tenantId, Guid eventId)
    {
        var receipt = queue.Find(tenantId, eventId);
        return receipt is null
            ? Result<ObservationReceipt>.Failure(HttpStatusCode.NotFound, ApiErrorCode.ROUTE_NOT_FOUND.ToString())
            : Result<ObservationReceipt>.Success(receipt);
    }
}
