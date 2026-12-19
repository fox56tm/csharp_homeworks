namespace HelpDeskService.Api.Entities;

/// <summary>
/// EF Core entity representing a comment attached to a support ticket.
/// </summary>
public class Comment
{
    public int Id { get; set; }

    public int TicketId { get; set; }

    public string Text { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public Ticket? Ticket { get; set; }
}
