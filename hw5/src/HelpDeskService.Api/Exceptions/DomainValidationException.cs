namespace HelpDeskService.Api.Exceptions;

/// <summary>
/// Exception thrown when business-level input validation fails.
/// </summary>
public class DomainValidationException(string message) : Exception(message);
