using Presentation.Models;
using System.Globalization;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace Presentation.Services;

public class UpdateHandler : IUpdateHandler
{
    private const string _dateFormat = "dd.MM.yyyy";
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

        if (!TryParseInput(text, out var currency, out var date, out var error))
        {
            await botClient.SendMessage(message.Chat.Id, error, cancellationToken: cancellationToken);
            return;
        }

        var rate = await _exchangeRateService.GetRateAsync(currency, date, cancellationToken);
        if (rate == null)
        {
            await botClient.SendMessage(message.Chat.Id, $"Дані для {currency} на {date} не знайдені",
                cancellationToken: cancellationToken);
            return;
        }

        var reply = BuildRateReply(currency, date, rate);

        await botClient.SendMessage(message.Chat.Id, reply, cancellationToken: cancellationToken);
    }

    private bool TryParseInput(string input, out string currency, out DateOnly date, out string error)
    {
        error = string.Empty;
        currency = string.Empty;
        date = default;

        var parts = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2)
        {
            error = "Некоректний формат запиту. Використовуйте формат: USD 12.08.2025";
            return false;
        }

        currency = parts[0].ToUpperInvariant();
        if (!_availableCurrencies.Contains(currency))
        {
            error = $"Валюта '{currency}' недоступна. Доступні валюти: {string.Join(", ", _availableCurrencies)}";
            return false;
        }

        if (!DateOnly.TryParseExact(parts[1], _dateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
        {
            error = $"Некоректний формат дати. Використовуйте формат: {_dateFormat} (наприклад, 12.08.2025)";
            return false;
        }

        return true;
    }

    private static string BuildRateReply(string currency, DateOnly date, ExchangeRateItem rate)
    {
        var reply = $"Курс {currency} - UAH на {date:dd.MM.yyyy}:\n";

        reply += "\nКурс ПриватБанку:\n";
        if (rate.PurchaseRate.HasValue && rate.SaleRate.HasValue)
        {
            reply += $"Покупка: {rate.PurchaseRate:F2} ₴\nПродаж: {rate.SaleRate:F2} ₴\n";
        }
        else
        {
            reply += "Дані відсутні.\n";
        }

        reply += "\nОфіційний курс НБУ:\n";
        if (rate.PurchaseRateNB.HasValue && rate.SaleRateNB.HasValue)
        {
            reply += $"Покупка: {rate.PurchaseRateNB:F2} ₴\nПродаж: {rate.SaleRateNB:F2} ₴\n";
        }
        else
        {
            reply += "Дані відсутні.";
        }

        return reply;
    }
}
