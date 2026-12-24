using HelpDeskService.Api.DTOs;

namespace HelpDeskService.Api.Services;

/// <summary>
/// Business logic layer for managing support tickets and comments.
/// </summary>
public interface ITicketService
{
    Task<TicketResponse> CreateTicketAsync(CreateTicketRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TicketResponse>> GetAllTicketsAsync(CancellationToken cancellationToken = default);

    Task<TicketResponse> GetTicketByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<TicketResponse> UpdateTicketStatusAsync(
        int id,
        UpdateTicketStatusRequest request,
        CancellationToken cancellationToken = default);

    Task<CommentResponse> AddCommentAsync(
        int ticketId,
        CreateCommentRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CommentResponse>> GetCommentsByTicketIdAsync(
        int ticketId,
        CancellationToken cancellationToken = default);
}
