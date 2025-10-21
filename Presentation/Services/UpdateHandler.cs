using Presentation.Interfaces;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace Presentation.Services;

public class UpdateHandler : IUpdateHandler
{
    private readonly IExchangeRateService _exchangeRateService;
    private readonly IExchangeRateReplyFormatter _replyFormatter;
    private readonly IUserRequestParser _userRequestParser;
    private readonly IReadOnlySet<string> _availableCurrencies;

    public UpdateHandler(IExchangeRateService exchangeRateService, IExchangeRateReplyFormatter replyFormatter,
        IUserRequestParser userRequestParser, IReadOnlySet<string> availableCurrencies)
    {
        _exchangeRateService = exchangeRateService ?? throw new ArgumentNullException(nameof(exchangeRateService));
        _replyFormatter = replyFormatter ?? throw new ArgumentNullException(nameof(replyFormatter));
        _userRequestParser = userRequestParser ?? throw new ArgumentNullException(nameof(userRequestParser));
        _availableCurrencies = availableCurrencies ?? throw new ArgumentNullException(nameof(availableCurrencies));
    }

    /// <inheritdoc/>
    public Task HandleErrorAsync(ITelegramBotClient botClient, Exception exception,
        HandleErrorSource source, CancellationToken cancellationToken)
    {
        Console.Error.WriteLine($"[{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}] Error from {source}: {exception}");
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
    {
        if (update.Type != UpdateType.Message || update.Message?.Text is null)
        {
            return;
        }

        var message = update.Message;
        var text = message.Text.Trim();

        if (text.Equals("/start", StringComparison.OrdinalIgnoreCase))
        {
            await botClient.SendMessage(message.Chat.Id, "Привіт! Надішліть запит у форматі: USD 12.08.2025\n" +
                "Я покажу курс до гривні на цю дату.", cancellationToken: cancellationToken);
            return;
        }

        var parseResult = _userRequestParser.Parse(text, _availableCurrencies);

        if (!parseResult.IsValid)
        {
            await botClient.SendMessage(message.Chat.Id, parseResult.ErrorMessage!, cancellationToken: cancellationToken);
            return;
        }

        var rate = await _exchangeRateService.GetRateAsync(parseResult.Currency, parseResult.Date, cancellationToken);
        if (rate == null)
        {
            await botClient.SendMessage(message.Chat.Id, $"Дані для {parseResult.Currency} на {parseResult.Date} не знайдені",
                cancellationToken: cancellationToken);
            return;
        }

        var reply = _replyFormatter.Format(parseResult.Currency, parseResult.Date, rate);

        await botClient.SendMessage(message.Chat.Id, reply, cancellationToken: cancellationToken);
    }
}
