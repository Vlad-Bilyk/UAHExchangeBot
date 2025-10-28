using Microsoft.Extensions.Logging;
using Presentation.Exceptions;
using Presentation.Interfaces;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace Presentation.Services;

/// <summary>
/// Handles incoming Telegram updates and delegates business logic.
/// </summary>
public class UpdateHandler : IUpdateHandler
{
    private readonly IExchangeRateService _exchangeRateService;
    private readonly IExchangeRateReplyFormatter _replyFormatter;
    private readonly IUserRequestParser _userRequestParser;
    private readonly IBotMessenger _botMessenger;
    private readonly ILogger<UpdateHandler> _logger;
    private IReadOnlySet<string> _availableCurrencies;

    public UpdateHandler(IExchangeRateService exchangeRateService, IExchangeRateReplyFormatter replyFormatter,
        IUserRequestParser userRequestParser, IReadOnlySet<string> availableCurrencies, IBotMessenger botMessenger,
        ILogger<UpdateHandler> logger)
    {
        _exchangeRateService = exchangeRateService ?? throw new ArgumentNullException(nameof(exchangeRateService));
        _replyFormatter = replyFormatter ?? throw new ArgumentNullException(nameof(replyFormatter));
        _userRequestParser = userRequestParser ?? throw new ArgumentNullException(nameof(userRequestParser));
        _availableCurrencies = availableCurrencies ?? throw new ArgumentNullException(nameof(availableCurrencies));
        _botMessenger = botMessenger ?? throw new ArgumentNullException(nameof(botMessenger));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public Task HandleErrorAsync(ITelegramBotClient botClient, Exception exception,
        HandleErrorSource source, CancellationToken cancellationToken)
    {
        _logger.LogError(exception, "Error from {Source}", source);
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
    {
        if (update.Type != UpdateType.Message || update.Message?.Text is null)
        {
            _logger.LogDebug("Ignoring update of type {Type}", update.Type);
            return;
        }

        var message = update.Message;

        try
        {
            await ProcessMessageAsync(message, cancellationToken);
        }
        catch (ApiUnavailableException ex)
        {
            _logger.LogWarning(ex, "PrivatBank API is unavailable");
            await _botMessenger.SendAsync(message.Chat.Id,
                "Наразі сервіс не доступний. Спробуйте пізніше.", cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during message processing");
            await _botMessenger.SendAsync(message.Chat.Id,
                "Вибачте, сталася помилка. Спробуйте пізніше.", cancellationToken);
        }
    }

    private async Task ProcessMessageAsync(Message message, CancellationToken cancellationToken)
    {
        var text = message!.Text!.Trim();

        if (text.Equals("/start", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogInformation("Handled /start command");
            var todayCurrencies = await GetAvailableCurrenciesAsync(cancellationToken);
            var messageText = BuildStartMessage(todayCurrencies);
            await _botMessenger.SendAsync(message.Chat.Id, messageText, cancellationToken);
            return;
        }

        if (text.Equals("/curr", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogInformation("Handled /curr command");
            var messageText = BuildCurrenciesMessage();
            await _botMessenger.SendAsync(message.Chat.Id, messageText, cancellationToken);
            return;
        }

        var availableCurrencies = await GetAvailableCurrenciesAsync(cancellationToken);
        var parseResult = _userRequestParser.Parse(text, availableCurrencies);

        if (!parseResult.IsValid)
        {
            _logger.LogWarning("Invalid request format. Input='{Input}'", text);
            await _botMessenger.SendAsync(message.Chat.Id, parseResult.ErrorMessage!, cancellationToken);
            return;
        }

        _logger.LogInformation("Parsed request: Currency={Currency}, Date={Date}",
            parseResult.Currency, parseResult.Date);

        var rate = await _exchangeRateService.GetExchangeRateItemAsync(parseResult.Currency, parseResult.Date, cancellationToken);
        if (rate == null)
        {
            _logger.LogWarning("Rate not found: Currency={Currency}, Date={Date}",
                parseResult.Currency, parseResult.Date);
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
            _logger.LogDebug("Using cached currency list. Count={Count}", _availableCurrencies.Count);
            return _availableCurrencies;
        }

        _availableCurrencies = await _exchangeRateService.GetAvailableCurrenciesAsync(cancellationToken);
        _logger.LogInformation("Available currencies loaded. Count={Count}", _availableCurrencies.Count);
        return _availableCurrencies;
    }

    private static string BuildStartMessage(IReadOnlySet<string> todayCurrencies)
    {
        var sample = string.Join(", ", todayCurrencies.Take(10));
        var extra = todayCurrencies.Count > 10 ? $"...і ще {todayCurrencies.Count - 10} валют." +
            $" Надішліть /curr, щоб побачити всі." : "";

        return "Привіт! Надішліть запит у форматі: \"USD 20.10.2025\" або просто \"USD\"\n" +
            "Я покажу курс до гривні на сьогодні або на вказану дату.\n\n" +
            $"Доступні валюти:\n{sample}\n{extra}";
    }

    private static string BuildCurrenciesMessage()
    {
        var lines = CurrencyCatalog.CurrenciesFullNamesUa
            .OrderBy(x => x.Key)
            .Select(x => $"{x.Key} - {x.Value}");

        return $"Доступні валюти (актуально на 28.10.2025):\n\n" +
            string.Join('\n', lines);
    }
}
