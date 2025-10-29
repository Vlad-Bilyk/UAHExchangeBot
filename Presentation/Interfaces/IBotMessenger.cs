namespace Presentation.Interfaces;

/// <summary>
/// Minimal abstraction for sending text messages via Telegram.
/// </summary>
public interface IBotMessenger
{
    /// <summary>
    /// Sends a plain text message to the given chat.
    /// </summary>
    /// <param name="chatId">Target chat identifier.</param>
    /// <param name="text">Message text.</param>
    /// <param name="ct">Cancellation token.</param>
    Task SendAsync(long chatId, string text, CancellationToken ct);
}
