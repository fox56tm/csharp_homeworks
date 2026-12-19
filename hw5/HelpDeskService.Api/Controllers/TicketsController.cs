using HelpDeskService.Api.DTOs;
using HelpDeskService.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace HelpDeskService.Api.Controllers;

/// <summary>
/// REST API controller for managing support tickets and comments.
/// </summary>
[ApiController]
[Route("tickets")]
public class TicketsController(ITicketService ticketService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(TicketResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TicketResponse>> CreateTicket(
        [FromBody] CreateTicketRequest request,
        CancellationToken cancellationToken)
    {
        var created = await ticketService.CreateTicketAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetTicketById), new { id = created.Id }, created);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<TicketResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TicketResponse>>> GetAllTickets(
        CancellationToken cancellationToken)
    {
        var tickets = await ticketService.GetAllTicketsAsync(cancellationToken);
        return Ok(tickets);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(TicketResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketResponse>> GetTicketById(
        int id,
        CancellationToken cancellationToken)
    {
        var ticket = await ticketService.GetTicketByIdAsync(id, cancellationToken);
        return Ok(ticket);
    }

    [HttpPut("{id:int}/status")]
    [ProducesResponseType(typeof(TicketResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketResponse>> UpdateTicketStatus(
        int id,
        [FromBody] UpdateTicketStatusRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await ticketService.UpdateTicketStatusAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpPost("{id:int}/comments")]
    [ProducesResponseType(typeof(CommentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CommentResponse>> AddComment(
        int id,
        [FromBody] CreateCommentRequest request,
        CancellationToken cancellationToken)
    {
        var created = await ticketService.AddCommentAsync(id, request, cancellationToken);
        return Created($"/tickets/{id}/comments", created);
    }

    [HttpGet("{id:int}/comments")]
    [ProducesResponseType(typeof(IReadOnlyList<CommentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<CommentResponse>>> GetComments(
        int id,
        CancellationToken cancellationToken)
    {
        var comments = await ticketService.GetCommentsByTicketIdAsync(id, cancellationToken);
        return Ok(comments);
    }
}
