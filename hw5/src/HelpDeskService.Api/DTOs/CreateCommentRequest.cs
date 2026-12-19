using System.ComponentModel.DataAnnotations;

namespace HelpDeskService.Api.DTOs;

/// <summary>
/// Request payload for adding a comment to a support ticket.
/// </summary>
public class CreateCommentRequest
{
    [Required(ErrorMessage = "Comment text is required.")]
    [StringLength(2000, MinimumLength = 1, ErrorMessage = "Comment text must be between 1 and 2000 characters.")]
    public string Text { get; set; } = string.Empty;
}
