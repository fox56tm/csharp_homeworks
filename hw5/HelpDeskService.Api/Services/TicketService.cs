using HelpDeskService.Api.DTOs;
using HelpDeskService.Api.Entities;
using HelpDeskService.Api.Events;
using HelpDeskService.Api.Exceptions;
using HelpDeskService.Api.Repositories;

namespace HelpDeskService.Api.Services;

/// <summary>
/// Implements business logic for support tickets and comments.
/// </summary>
public class TicketService(
    ITicketRepository repository,
    ITicketStatusEventProducer eventProducer) : ITicketService
{
    private const int MaxTitleLength = 200;
    private const int MaxDescriptionLength = 4000;
    private const int MaxCommentLength = 2000;

    public async Task<TicketResponse> CreateTicketAsync(
        CreateTicketRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var title = ValidateRequiredText(request.Title, "Title", MaxTitleLength);
        var description = ValidateRequiredText(request.Description, "Description", MaxDescriptionLength);

        var now = DateTimeOffset.UtcNow;
        var ticket = new Ticket
        {
            Title = title,
            Description = description,
            Status = TicketStatus.New,
            CreatedAt = now,
            UpdatedAt = now
        };

        var created = await repository.AddTicketAsync(ticket, cancellationToken);
        return MapTicket(created);
    }

    public async Task<IReadOnlyList<TicketResponse>> GetAllTicketsAsync(CancellationToken cancellationToken = default)
    {
        var tickets = await repository.GetAllTicketsAsync(cancellationToken);
        return tickets.Select(MapTicket).ToList();
    }

    public async Task<TicketResponse> GetTicketByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(id);

        var ticket = await repository.GetTicketByIdAsync(id, cancellationToken)
            ?? throw new TicketNotFoundException(id);

        return MapTicket(ticket);
    }

    public async Task<TicketResponse> UpdateTicketStatusAsync(
        int id,
        UpdateTicketStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(id);
        ArgumentNullException.ThrowIfNull(request);

        if (!TicketStatusExtensions.TryParseApiString(request.Status, out var newStatus))
        {
            throw new DomainValidationException(
                "Invalid status. Allowed values are: NEW, IN_PROGRESS, CLOSED.");
        }

        var ticket = await repository.GetTicketByIdAsync(id, cancellationToken)
            ?? throw new TicketNotFoundException(id);

        var oldStatus = ticket.Status;
        ticket.Status = newStatus;
        ticket.UpdatedAt = DateTimeOffset.UtcNow;

        var updated = await repository.UpdateTicketAsync(ticket, cancellationToken);

        if (oldStatus != newStatus)
        {
            await eventProducer.PublishStatusChangedAsync(
                new TicketStatusChangedEvent(
                    updated.Id,
                    oldStatus.ToApiString(),
                    newStatus.ToApiString()),
                cancellationToken);
        }

        return MapTicket(updated);
    }

    public async Task<CommentResponse> AddCommentAsync(
        int ticketId,
        CreateCommentRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(ticketId);
        ArgumentNullException.ThrowIfNull(request);

        var text = ValidateRequiredText(request.Text, "Comment text", MaxCommentLength);

        if (!await repository.TicketExistsAsync(ticketId, cancellationToken))
        {
            throw new TicketNotFoundException(ticketId);
        }

        var comment = new Comment
        {
            TicketId = ticketId,
            Text = text,
            CreatedAt = DateTimeOffset.UtcNow
        };

        var created = await repository.AddCommentAsync(comment, cancellationToken);
        return MapComment(created);
    }

    public async Task<IReadOnlyList<CommentResponse>> GetCommentsByTicketIdAsync(
        int ticketId,
        CancellationToken cancellationToken = default)
    {
        ValidatePositiveId(ticketId);

        if (!await repository.TicketExistsAsync(ticketId, cancellationToken))
        {
            throw new TicketNotFoundException(ticketId);
        }

        var comments = await repository.GetCommentsByTicketIdAsync(ticketId, cancellationToken);
        return comments.Select(MapComment).ToList();
    }

    private static void ValidatePositiveId(int id)
    {
        if (id <= 0)
        {
            throw new DomainValidationException("Ticket ID must be a positive integer.");
        }
    }

    private static string ValidateRequiredText(string? value, string fieldName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainValidationException($"{fieldName} must not be empty.");
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new DomainValidationException($"{fieldName} must not exceed {maxLength} characters.");
        }

        return trimmed;
    }

    private static TicketResponse MapTicket(Ticket ticket) => new()
    {
        Id = ticket.Id,
        Title = ticket.Title,
        Description = ticket.Description,
        Status = ticket.Status.ToApiString(),
        CreatedAt = ticket.CreatedAt,
        UpdatedAt = ticket.UpdatedAt
    };

    private static CommentResponse MapComment(Comment comment) => new()
    {
        Id = comment.Id,
        TicketId = comment.TicketId,
        Text = comment.Text,
        CreatedAt = comment.CreatedAt
    };
}
