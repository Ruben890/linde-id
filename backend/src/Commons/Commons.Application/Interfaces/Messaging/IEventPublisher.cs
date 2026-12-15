namespace Commons.Application.Interfaces.Messaging;

public interface IEventPublisher
{
    Task PublishJsonAsync(string topic, string key, string json, CancellationToken cancellationToken);
}
