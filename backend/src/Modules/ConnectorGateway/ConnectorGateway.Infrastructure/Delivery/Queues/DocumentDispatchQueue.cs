using System.Net;
using System.Security.Cryptography;
using System.Threading.Channels;
using Commons.Application.DTOs.Results;
using Commons.Contracts.Connector.V1;
using Commons.Contracts.Http;
using ConnectorGateway.Application.Configuration;
using ConnectorGateway.Application.DTOs;
using ConnectorGateway.Application.Enums;
using ConnectorGateway.Application.Interfaces;
using Google.Protobuf;
using Microsoft.Extensions.Caching.Memory;

namespace ConnectorGateway.Infrastructure.Delivery.Queues;

public sealed class DocumentDispatchQueue(DocumentDispatchOptions options) : IDocumentDispatchQueue, IDisposable
{
    private readonly Channel<DocumentScanned> queue = Channel.CreateBounded<DocumentScanned>(options.Capacity);
    private readonly MemoryCache receipts = new(new MemoryCacheOptions { SizeLimit = options.ReceiptCapacity });
    private readonly object gate = new();

    public Result<ObservationReceipt> Enqueue(DocumentScanned document)
    {
        var tenant = Guid.Parse(document.TenantId);
        var id = Guid.Parse(document.EventId);
        var fingerprint = Convert.ToHexString(SHA256.HashData(document.ToByteArray()));
        lock (gate)
        {
            if (receipts.TryGetValue<(string Fingerprint, ObservationReceipt Receipt)>((tenant, id), out var existing))
            {
                return existing.Fingerprint == fingerprint
                    ? Result<ObservationReceipt>.Success(existing.Receipt, HttpStatusCode.Accepted)
                    : Result<ObservationReceipt>.Failure(HttpStatusCode.Conflict, ApiErrorCode.VERSION_CONFLICT.ToString());
            }
            if (!queue.Writer.TryWrite(document.Clone()))
            {
                return Result<ObservationReceipt>.Failure(HttpStatusCode.ServiceUnavailable,
                    ApiErrorCode.REQUEST_LIMIT_REACHED.ToString(), true);
            }
            var receipt = new ObservationReceipt(id, ObservationDispatchStatus.Pending);
            receipts.Set((tenant, id), (fingerprint, receipt), EntryOptions());
            return Result<ObservationReceipt>.Success(receipt, HttpStatusCode.Accepted);
        }
    }

    public ObservationReceipt? Find(Guid tenantId, Guid eventId)
    {
        lock (gate)
        {
            return receipts.TryGetValue<(string Fingerprint, ObservationReceipt Receipt)>((tenantId, eventId), out var value)
                ? value.Receipt : null;
        }
    }

    public IAsyncEnumerable<DocumentScanned> ReadAllAsync(CancellationToken cancellationToken) =>
        queue.Reader.ReadAllAsync(cancellationToken);

    public void Complete(Guid tenantId, Guid eventId, ObservationDispatchStatus status, DocumentVerificationStatus verification = DocumentVerificationStatus.NotEvaluated)
    {
        lock (gate)
        {
            if (receipts.TryGetValue<(string Fingerprint, ObservationReceipt Receipt)>((tenantId, eventId), out var value))
            {
                receipts.Set((tenantId, eventId), (value.Fingerprint, new ObservationReceipt(eventId, status, verification)), EntryOptions());
            }
        }
    }

    public void Dispose()
    {
        queue.Writer.TryComplete();
        receipts.Dispose();
    }

    private MemoryCacheEntryOptions EntryOptions() => new()
    {
        Size = 1,
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(options.ReceiptMinutes)
    };
}
