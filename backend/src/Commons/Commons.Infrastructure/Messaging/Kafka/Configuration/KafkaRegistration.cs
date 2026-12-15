using Commons.Application.Interfaces.Messaging;
using Commons.Infrastructure.Messaging.Kafka.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Commons.Infrastructure.Messaging.Kafka.Configuration;

public static class KafkaRegistration
{
    public static IServiceCollection AddKafkaMessaging(this IServiceCollection services, string bootstrapServers)
    {
        if (string.IsNullOrWhiteSpace(bootstrapServers))
        {
            throw new ArgumentException("Kafka brokers are required.");
        }
        var existing = services.FirstOrDefault(item => item.ServiceType == typeof(KafkaOptions))?.ImplementationInstance as KafkaOptions;
        if (existing is not null && existing.BootstrapServers != bootstrapServers)
        {
            throw new InvalidOperationException("Modules must share the configured Kafka transport in this host.");
        }
        services.TryAddSingleton(new KafkaOptions(bootstrapServers));
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IEventPublisher, KafkaEventPublisher>();
        return services;
    }
}
