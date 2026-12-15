using Commons.Infrastructure.Messaging.Kafka.Configuration;
using Commons.Infrastructure.Messaging.Kafka.Hosting;
using Commons.Infrastructure.Messaging.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Verification.Application.Constants.Events;
using Verification.Application.DTOs.Events;
using Verification.Infrastructure.Configuration.Options;
using Verification.Infrastructure.Messaging.Handlers;
using Verification.Infrastructure.Messaging.Serialization;

namespace Verification.Infrastructure.Messaging.Workers;

internal sealed class CaptureQualityWorker(IServiceScopeFactory scopes, KafkaOptions kafka, CaptureProcessingOptions captures)
    : KafkaConsumerWorker<CaptureEvent, CaptureQualityEventHandler>(scopes, kafka,
        new KafkaSubscription(captures.QualityConsumerGroup, [EventNames.Uploaded, EventNames.LegacyUploaded], EventJson.Options),
        new CaptureEventCodec());
