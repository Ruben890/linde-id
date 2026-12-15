namespace Commons.Infrastructure.Messaging.Kafka.Exceptions;

public sealed class EventPublishException() : IOException("Event publication was not confirmed.");
