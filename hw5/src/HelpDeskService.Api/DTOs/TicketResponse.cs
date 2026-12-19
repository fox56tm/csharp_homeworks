namespace HelpDeskService.Api.DTOs;

/// <summary>
/// Response DTO representing a support ticket.
/// </summary>
public class TicketResponse
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
