using System.Text.Json;
using HelpDeskService.Api.Exceptions;

namespace HelpDeskService.Api.Middleware;

/// <summary>
/// Translates domain and validation exceptions into standard HTTP JSON responses.
/// </summary>
public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (TicketNotFoundException ex)
        {
            logger.LogWarning(ex, "Ticket not found: {TicketId}", ex.TicketId);
            await WriteErrorAsync(context, StatusCodes.Status404NotFound, ex.Message);
        }
        catch (DomainValidationException ex)
        {
            logger.LogWarning(ex, "Validation error: {Message}", ex.Message);
            await WriteErrorAsync(context, StatusCodes.Status400BadRequest, ex.Message);
        }
        catch (BadHttpRequestException ex)
        {
            logger.LogWarning(ex, "Bad HTTP request: {Message}", ex.Message);
            await WriteErrorAsync(context, StatusCodes.Status400BadRequest, "Malformed request payload.");
        }
    }

    private static async Task WriteErrorAsync(HttpContext context, int statusCode, string message)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var payload = JsonSerializer.Serialize(new { error = message });
        await context.Response.WriteAsync(payload);
    }
}
