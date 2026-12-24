namespace HelpDeskService.Api.Entities;

/// <summary>
/// Represents the lifecycle status of a support ticket.
/// </summary>
public enum TicketStatus
{
    New,
    InProgress,
    Closed
}

/// <summary>
/// Helper methods for converting between <see cref="TicketStatus"/> and its API/database string representation.
/// </summary>
public static class TicketStatusExtensions
{
    public static string ToApiString(this TicketStatus status) => status switch
    {
        TicketStatus.New => "NEW",
        TicketStatus.InProgress => "IN_PROGRESS",
        TicketStatus.Closed => "CLOSED",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unsupported ticket status.")
    };

    public static bool TryParseApiString(string? value, out TicketStatus status)
    {
        switch (value?.Trim().ToUpperInvariant())
        {
            case "NEW":
                status = TicketStatus.New;
                return true;
            case "IN_PROGRESS":
                status = TicketStatus.InProgress;
                return true;
            case "CLOSED":
                status = TicketStatus.Closed;
                return true;
            default:
                status = default;
                return false;
        }
    }
}
