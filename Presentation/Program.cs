using Presentation.Services;
using Telegram.Bot;
using Telegram.Bot.Polling;

var httpClient = new HttpClient();
using var cts = new CancellationTokenSource();
var bot = new TelegramBotClient("8491217776:AAETRybP7Tw2e41ixhy2qoI1-ZIytIKrsuo", cancellationToken: cts.Token);

var exchangeRateService = new PrivatBankExchangeRateService(httpClient);
var availableCurrencies = await exchangeRateService.GetAvailableCurrenciesAsync(cts.Token);

var handler = new UpdateHandler(exchangeRateService, availableCurrencies);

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