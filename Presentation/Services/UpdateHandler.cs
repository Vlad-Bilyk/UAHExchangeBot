using Presentation.Helpers;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace Presentation.Services;

public class UpdateHandler : IUpdateHandler
{
    private readonly PrivatBankExchangeRateService _exchangeRateService;
    private readonly HashSet<string> _availableCurrencies;

    public UpdateHandler(PrivatBankExchangeRateService exchangeRateService, HashSet<string> availableCurrencies)
    {
        _exchangeRateService = exchangeRateService ?? throw new ArgumentNullException(nameof(exchangeRateService));
        _availableCurrencies = availableCurrencies ?? throw new ArgumentNullException(nameof(availableCurrencies));
    }

    public Task HandleErrorAsync(ITelegramBotClient botClient, Exception exception,
        HandleErrorSource source, CancellationToken cancellationToken)
    {
        Console.WriteLine($"Error occurred: {exception.Message}");
        return Task.CompletedTask;
    }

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

        var parseResult = UserRequestParser.Parse(text, _availableCurrencies);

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

        var reply = ExchangeRateReplyFormatter.Format(parseResult.Currency, parseResult.Date, rate);

        await botClient.SendMessage(message.Chat.Id, reply, cancellationToken: cancellationToken);
    }
}
