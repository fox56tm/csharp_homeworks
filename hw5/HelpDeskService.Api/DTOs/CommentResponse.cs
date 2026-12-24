namespace HelpDeskService.Api.DTOs;

/// <summary>
/// Response DTO representing a comment on a support ticket.
/// </summary>
public class CommentResponse
{
    public int Id { get; set; }

    public int TicketId { get; set; }

    public string Text { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }
}
