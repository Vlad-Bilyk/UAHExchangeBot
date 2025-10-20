namespace Presentation.Models;

public record ParseResult(bool IsValid, string Currency, DateOnly Date, string? ErrorMessage);
