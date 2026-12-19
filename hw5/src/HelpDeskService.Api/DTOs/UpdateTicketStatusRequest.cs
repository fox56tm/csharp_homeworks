using System.ComponentModel.DataAnnotations;

namespace HelpDeskService.Api.DTOs;

/// <summary>
/// Request payload for updating a ticket's status.
/// </summary>
public class UpdateTicketStatusRequest
{
    [Required(ErrorMessage = "Status is required.")]
    public string Status { get; set; } = string.Empty;
}
