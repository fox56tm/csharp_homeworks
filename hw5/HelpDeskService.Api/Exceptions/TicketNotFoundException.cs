namespace HelpDeskService.Api.Exceptions;

/// <summary>
/// Exception thrown when a requested ticket does not exist.
/// </summary>
public class TicketNotFoundException(int ticketId)
    : Exception($"Ticket with ID {ticketId} was not found.")
{
    public int TicketId { get; } = ticketId;
}
