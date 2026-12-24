using HelpDeskService.Api.Events;

namespace HelpDeskService.Api.Services;

/// <summary>
/// Publishes ticket status change events.
/// </summary>
public interface ITicketStatusEventProducer
{
    Task PublishStatusChangedAsync(
        TicketStatusChangedEvent statusChangedEvent,
        CancellationToken cancellationToken = default);
}
