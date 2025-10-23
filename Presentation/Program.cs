using Presentation.Helpers;
using Presentation.Services;
using System.Configuration;
using Telegram.Bot;
using Telegram.Bot.Polling;

var token = ConfigurationManager.AppSettings["Telegram:BotToken"];
if (string.IsNullOrWhiteSpace(token))
{
    await Console.Error.WriteLineAsync("Telegram Bot Token is missing.");
    return;
}

using var httpClient = new HttpClient();
using var cts = new CancellationTokenSource();

var bot = new TelegramBotClient(token, cancellationToken: cts.Token);

var exchangeRateService = new PrivatBankExchangeRateService(httpClient);
var replyFormatter = new ExchangeRateReplyFormatter();
var userRequestParser = new UserRequestParser();
var availableCurrencies = await exchangeRateService.GetAvailableCurrenciesAsync(cts.Token);
var botMessenger = new BotMessenger(bot);

var handler = new UpdateHandler(exchangeRateService, replyFormatter, userRequestParser, availableCurrencies, botMessenger);

var receiverOptions = new ReceiverOptions
{
    AllowedUpdates = []
};

bot.StartReceiving(
    updateHandler: handler,
    receiverOptions: receiverOptions,
    cancellationToken: cts.Token);

var me = await bot.GetMe();
Console.WriteLine($"@{me.Username} is running... Press Enter to terminate");
Console.ReadLine();
await cts.CancelAsync();