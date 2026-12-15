using Documents.Infrastructure.Transport.DTOs;
using Documents.Infrastructure.Transport.Enums;
using System.Net;
using Documents.Infrastructure.Transport.Interfaces;
using Commons.Application.DTOs.Results;
using Commons.Contracts.Connector.V1;
using Polly;
using Polly.Retry;
using Documents.Application.DTOs.Documents;
using Documents.Application.Interfaces;
using Documents.Domain.Enums;
using Documents.Infrastructure.Configuration.Options;

namespace Documents.Infrastructure.Transport;

public sealed class GatewayObservationPublisher(IObservationTransport transport, DocumentProcessingOptions options) : IDocumentObservationPublisher
{
    private readonly ResiliencePipeline<Result<DocumentObservationReceipt>?> retries = new ResiliencePipelineBuilder<Result<DocumentObservationReceipt>?>().AddRetry(new RetryStrategyOptions<Result<DocumentObservationReceipt>?>
    {
        ShouldHandle = new PredicateBuilder<Result<DocumentObservationReceipt>?>().Handle<HttpRequestException>()
            .HandleResult(result => result?.StatusCode == (int)HttpStatusCode.TooManyRequests || result?.StatusCode >= 500),
        MaxRetryAttempts = options.ObservationRetryAttempts,
        Delay = TimeSpan.FromMilliseconds(options.ObservationRetryDelayMilliseconds),
        UseJitter = true,
        BackoffType = DelayBackoffType.Exponential
    }).Build();

    public async Task<DocumentObservationResult> PublishAsync(DocumentInput input, ExtractedDocument document, CancellationToken cancellationToken)
    {
        var message = input.Event;
        var names = (document.Names ?? string.Empty).Split("<<", 2, StringSplitOptions.None);
        var payload = new DocumentScanned
        {
            EventId = message.EventId.ToString(),
            TenantId = message.TenantId.ToString(),
            VerificationId = message.VerificationId.ToString(),
            CorrelationId = message.CorrelationId.ToString(),
            CaptureId = message.CaptureId.ToString(),
            AttemptNumber = (uint)message.AttemptNumber,
            IssuingCountryAlpha3 = document.Country,
            DocumentType = document.Kind == DocumentKind.Passport ? DocumentType.Passport : DocumentType.NationalId,
            DocumentNumber = (document.Kind == DocumentKind.Passport
                ? document.DocumentNumber : document.NationalIdentifier ?? document.DocumentNumber) ?? string.Empty,
            Identity = new IdentityRecord
            {
                FamilyNames = names[0].Replace('<', ' ').Trim(),
                GivenNames = names.Length == 2 ? names[1].Replace('<', ' ').Trim() : string.Empty,
                NationalityAlpha3 = document.Nationality ?? string.Empty
            },
            GivenNamesTruncated = document.GivenNamesTruncated,
            ExtractionVersion = "aws-textract/document-pair-2",
            OccurredAtUnixMs = message.OccurredAt.ToUnixTimeMilliseconds()
        };
        if (input.ObservedTag is { } tag)
        {
            payload.Tags.Add(tag);
        }
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(options.ObservationTimeoutSeconds));
        var response = await retries.ExecuteAsync(async token => await transport.SubmitAsync(payload, token), deadline.Token);
        var receipt = response?.Value;
        while (receipt?.Status == DocumentObservationReceiptStatus.Pending)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(options.ObservationPollMilliseconds), deadline.Token);
            response = await transport.FindAsync(message.TenantId, message.EventId, deadline.Token);
            receipt = response?.Value;
        }
        var delivery = receipt?.Status switch
        {
            DocumentObservationReceiptStatus.Delivered => DocumentDeliveryStatus.Delivered,
            DocumentObservationReceiptStatus.Cancelled => DocumentDeliveryStatus.Cancelled,
            _ => DocumentDeliveryStatus.NotDelivered
        };
        var outcome = receipt?.Verification switch
        {
            DocumentVerificationStatus.VerifiedAgainstSource => DocumentValidationOutcome.VerifiedAgainstSource,
            DocumentVerificationStatus.NotValid => DocumentValidationOutcome.NotValid,
            DocumentVerificationStatus.Cancelled => DocumentValidationOutcome.Cancelled,
            DocumentVerificationStatus.NotEvaluated => DocumentValidationOutcome.IssuerNotVerified,
            _ => DocumentValidationOutcome.Unavailable
        };
        return new(delivery, outcome);
    }

}
