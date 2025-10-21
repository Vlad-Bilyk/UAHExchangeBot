namespace Presentation.Models;

/// <summary>
/// Contains parsed data from user request, including validation status and extracted parameters.
/// </summary>
public record UserRequestParseResult(bool IsValid, string Currency, DateOnly Date, string? ErrorMessage);
