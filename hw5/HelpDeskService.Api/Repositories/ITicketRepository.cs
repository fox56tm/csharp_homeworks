using HelpDeskService.Api.Entities;

namespace HelpDeskService.Api.Repositories;

/// <summary>
/// Data access abstraction for support tickets and their comments.
/// </summary>
public interface ITicketRepository
{
    Task<Ticket> AddTicketAsync(Ticket ticket, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Ticket>> GetAllTicketsAsync(CancellationToken cancellationToken = default);

    Task<Ticket?> GetTicketByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<Ticket> UpdateTicketAsync(Ticket ticket, CancellationToken cancellationToken = default);

    Task<bool> TicketExistsAsync(int id, CancellationToken cancellationToken = default);

    Task<Comment> AddCommentAsync(Comment comment, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Comment>> GetCommentsByTicketIdAsync(int ticketId, CancellationToken cancellationToken = default);
}
