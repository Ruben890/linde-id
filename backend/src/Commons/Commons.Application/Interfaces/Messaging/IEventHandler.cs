using Commons.Application.DTOs.Messaging;

namespace Commons.Application.Interfaces.Messaging;

public interface IEventHandler<in TMessage>
{
    Task HandleAsync(TMessage message, EventPosition position, CancellationToken cancellationToken);

    Task RejectAsync(EventPosition position, CancellationToken cancellationToken);
}
