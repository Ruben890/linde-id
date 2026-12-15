using Commons.Contracts.Documents.Events;
using Commons.Contracts.Events;
using Commons.Infrastructure.Messaging.Kafka.Configuration;
using Commons.Infrastructure.Messaging.Kafka.Hosting;
using Commons.Infrastructure.Messaging.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Verification.Infrastructure.Configuration.Options;
using Verification.Infrastructure.Messaging.Handlers;
using Verification.Infrastructure.Messaging.Serialization;

namespace Verification.Infrastructure.Messaging.Workers;

public sealed class DocumentOutcomeWorker(IServiceScopeFactory scopes, KafkaOptions kafka, CaptureProcessingOptions captures)
    : KafkaConsumerWorker<DocumentProgressUpdate, DocumentOutcomeEventHandler>(scopes, kafka,
        new KafkaSubscription(captures.ConsumerGroup + "-documents", [DocumentEventTypes.Validated, DocumentEventTypes.PreviousValidated], EventJson.Options),
        new DocumentOutcomeCodec());
