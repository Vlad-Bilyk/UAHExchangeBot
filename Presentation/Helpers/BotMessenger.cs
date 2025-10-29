using Presentation.Interfaces;
using Telegram.Bot;

namespace Presentation.Helpers;

/// <summary>
/// Telegram-specific adapter that implements <see cref="IBotMessenger"/>
/// using <see cref="ITelegramBotClient"/>.
/// </summary>
public class BotMessenger : IBotMessenger
{
    private readonly ITelegramBotClient _botClient;

    public BotMessenger(ITelegramBotClient botClient)
    {
        _botClient = botClient ?? throw new ArgumentNullException(nameof(botClient));
    }

    /// <inheritdoc/>
    public async Task SendAsync(long chatId, string text, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(text);
        await _botClient.SendMessage(chatId, text, cancellationToken: ct);
    }
}
