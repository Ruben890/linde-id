using Commons.Infrastructure.Messaging.Kafka.Configuration;
using Commons.Infrastructure.Messaging.Kafka.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Verification.Application.Constants.Events;
using Verification.Application.DTOs.Events;
using Verification.Infrastructure.Configuration.Options;
using Verification.Infrastructure.Messaging.Handlers;
using Commons.Infrastructure.Messaging.Serialization;
using Verification.Infrastructure.Messaging.Serialization;

namespace Verification.Infrastructure.Messaging.Workers;

public sealed class OrchestratorWorker(IServiceScopeFactory scopes, KafkaOptions kafka, CaptureProcessingOptions captures)
    : KafkaConsumerWorker<CaptureEvent, CaptureStateEventHandler>(scopes, kafka,
        new KafkaSubscription(captures.ConsumerGroup, [EventNames.Uploaded, EventNames.Quality, EventNames.LegacyUploaded, EventNames.LegacyQuality], EventJson.Options), new CaptureEventCodec());
