using HelpDeskService.Api.Data;
using HelpDeskService.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace HelpDeskService.Api.Repositories;

/// <summary>
/// Entity Framework Core implementation of <see cref="ITicketRepository"/>.
/// </summary>
public class TicketRepository(AppDbContext dbContext) : ITicketRepository
{
    public async Task<Ticket> AddTicketAsync(Ticket ticket, CancellationToken cancellationToken = default)
    {
        dbContext.Tickets.Add(ticket);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ticket;
    }

    public async Task<IReadOnlyList<Ticket>> GetAllTicketsAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.Tickets
            .AsNoTracking()
            .OrderByDescending(t => t.CreatedAt)
            .ThenByDescending(t => t.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<Ticket?> GetTicketByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Tickets
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
    }

    public async Task<Ticket> UpdateTicketAsync(Ticket ticket, CancellationToken cancellationToken = default)
    {
        dbContext.Tickets.Update(ticket);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ticket;
    }

    public async Task<bool> TicketExistsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Tickets
            .AnyAsync(t => t.Id == id, cancellationToken);
    }

    public async Task<Comment> AddCommentAsync(Comment comment, CancellationToken cancellationToken = default)
    {
        dbContext.Comments.Add(comment);
        await dbContext.SaveChangesAsync(cancellationToken);
        return comment;
    }

    public async Task<IReadOnlyList<Comment>> GetCommentsByTicketIdAsync(
        int ticketId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Comments
            .AsNoTracking()
            .Where(c => c.TicketId == ticketId)
            .OrderBy(c => c.CreatedAt)
            .ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);
    }
}
