namespace HelpDeskService.Api.Events;

/// <summary>
/// Event published to Kafka when a ticket's status changes.
/// </summary>
public sealed record TicketStatusChangedEvent(
    int TicketId,
    string OldStatus,
    string NewStatus);
