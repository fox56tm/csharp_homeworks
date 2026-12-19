using System.ComponentModel.DataAnnotations;

namespace HelpDeskService.Api.DTOs;

/// <summary>
/// Request payload for creating a new support ticket.
/// </summary>
public class CreateTicketRequest
{
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "Title must be between 1 and 200 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required.")]
    [StringLength(4000, MinimumLength = 1, ErrorMessage = "Description must be between 1 and 4000 characters.")]
    public string Description { get; set; } = string.Empty;
}
