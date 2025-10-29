using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Polling;

namespace Presentation.Services;

/// <summary>
/// Background worker that starts Telegram receiving and stops it on shutdown.
/// </summary>
public class BotHostedService : BackgroundService
{
    private readonly ITelegramBotClient _botClient;
    private readonly IUpdateHandler _updateHandler;
    private readonly ILogger<BotHostedService> _logger;
    private readonly ReceiverOptions _receiverOptions = new()
    {
        AllowedUpdates = []
    };

    public BotHostedService(ITelegramBotClient botClient, IUpdateHandler updateHandler,
        ILogger<BotHostedService> logger)
    {
        _botClient = botClient ?? throw new ArgumentNullException(nameof(botClient));
        _updateHandler = updateHandler ?? throw new ArgumentNullException(nameof(updateHandler));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var me = await _botClient.GetMe(stoppingToken);
        _logger.LogInformation("@{Username} is running. Press Ctrl+C to terminate.", me.Username);

        _botClient.StartReceiving(
            updateHandler: _updateHandler,
            receiverOptions: _receiverOptions,
            cancellationToken: stoppingToken);

        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
        }
        catch (OperationCanceledException ex)
        {
            _logger.LogInformation(ex, "Stopping Telegram receiver...");
        }
    }
}
