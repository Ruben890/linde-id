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

public sealed class DocumentExtractionWorker(IServiceScopeFactory scopes, KafkaOptions kafka, DocumentProcessingOptions documents)
    : KafkaConsumerWorker<DocumentWorkItem, DocumentExtractionEventHandler>(scopes, kafka,
        new KafkaSubscription(documents.ConsumerGroup, [DocumentEventTypes.Uploaded, DocumentEventTypes.LegacyUploaded], EventJson.Options), new DocumentEventCodec());
