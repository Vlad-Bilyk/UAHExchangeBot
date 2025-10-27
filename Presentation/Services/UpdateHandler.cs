using Presentation.Exceptions;
using Presentation.Interfaces;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace Presentation.Services;

/// <summary>
/// 
/// </summary>
public class UpdateHandler : IUpdateHandler
{
    private readonly IExchangeRateService _exchangeRateService;
    private readonly IExchangeRateReplyFormatter _replyFormatter;
    private readonly IUserRequestParser _userRequestParser;
    private readonly IBotMessenger _botMessenger;
    private IReadOnlySet<string> _availableCurrencies;

    public UpdateHandler(IExchangeRateService exchangeRateService, IExchangeRateReplyFormatter replyFormatter,
        IUserRequestParser userRequestParser, IReadOnlySet<string> availableCurrencies, IBotMessenger botMessenger)
    {
        _exchangeRateService = exchangeRateService ?? throw new ArgumentNullException(nameof(exchangeRateService));
        _replyFormatter = replyFormatter ?? throw new ArgumentNullException(nameof(replyFormatter));
        _userRequestParser = userRequestParser ?? throw new ArgumentNullException(nameof(userRequestParser));
        _availableCurrencies = availableCurrencies ?? throw new ArgumentNullException(nameof(availableCurrencies));
        _botMessenger = botMessenger ?? throw new ArgumentNullException(nameof(botMessenger));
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

        try
        {
            await ProcessMessageAsync(message, cancellationToken);
        }
        catch (ApiUnavailableException)
        {
            await _botMessenger.SendAsync(message.Chat.Id,
                "Наразі сервіс не доступний. Спробуйте пізніше.", cancellationToken);
        }
        catch (Exception)
        {
            await _botMessenger.SendAsync(message.Chat.Id,
                "Вибачте, сталася помилка. Спробуйте пізніше.", cancellationToken);
        }
    }

    private async Task ProcessMessageAsync(Message message, CancellationToken cancellationToken)
    {
        var text = message!.Text!.Trim();

        if (text.Equals("/start", StringComparison.OrdinalIgnoreCase))
        {
            await _botMessenger.SendAsync(message.Chat.Id, "Привіт! Надішліть запит у форматі: USD 20.10.2025\n" +
                "Я покажу курс до гривні на цю дату.", cancellationToken);
            return;
        }

        var availableCurrencies = await GetAvailableCurrenciesAsync(cancellationToken);

        var parseResult = _userRequestParser.Parse(text, availableCurrencies);

        if (!parseResult.IsValid)
        {
            await _botMessenger.SendAsync(message.Chat.Id, parseResult.ErrorMessage!, cancellationToken);
            return;
        }

        var rate = await _exchangeRateService.GetExchangeRateItemAsync(parseResult.Currency, parseResult.Date, cancellationToken);
        if (rate == null)
        {
            await _botMessenger.SendAsync(message.Chat.Id,
                $"Дані для {parseResult.Currency} на {parseResult.Date} не знайдені.", cancellationToken);
            return;
        }

        var reply = _replyFormatter.Format(parseResult.Currency, parseResult.Date, rate);
        await _botMessenger.SendAsync(message.Chat.Id, reply, cancellationToken);
    }

    private async Task<IReadOnlySet<string>> GetAvailableCurrenciesAsync(CancellationToken cancellationToken)
    {
        if (_availableCurrencies.Count != 0)
        {
            return _availableCurrencies;
        }

        _availableCurrencies = await _exchangeRateService.GetAvailableCurrenciesAsync(cancellationToken);
        return _availableCurrencies;
    }
}
