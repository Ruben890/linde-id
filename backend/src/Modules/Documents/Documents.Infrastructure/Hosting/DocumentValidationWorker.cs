using Documents.Infrastructure.Messaging.Serialization;
using Commons.Infrastructure.Messaging.Kafka.Configuration;
using Commons.Infrastructure.Messaging.Kafka.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Commons.Contracts.Events;
using Documents.Application.DTOs.Events;
using Documents.Infrastructure.Configuration.Options;
using Documents.Infrastructure.Messaging.Handlers;
using Commons.Infrastructure.Messaging.Serialization;

namespace Documents.Infrastructure.Hosting;

public sealed class DocumentValidationWorker(IServiceScopeFactory scopes, KafkaOptions kafka, DocumentProcessingOptions documents)
    : KafkaConsumerWorker<DocumentWorkItem, DocumentValidationEventHandler>(scopes, kafka,
        new KafkaSubscription(documents.ValidationConsumerGroup, [DocumentEventTypes.Extracted, DocumentEventTypes.PreviousExtracted, DocumentEventTypes.LegacyExtracted], EventJson.Options), new DocumentEventCodec());
