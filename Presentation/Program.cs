using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Presentation.Helpers;
using Presentation.Interfaces;
using Presentation.Services;
using Serilog;
using System.Configuration;
using Telegram.Bot;
using Telegram.Bot.Polling;

var host = Host.CreateDefaultBuilder(args)
    .UseSerilog((context, services, configuration) =>
    {
        configuration
        .MinimumLevel.Information()
        .Enrich.FromLogContext()
        .WriteTo.Console()
        .WriteTo.File(
            path: "logs/app-.log",
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: 7,
            shared: true);
    })
    .ConfigureServices((context, services) =>
    {
        services.AddHttpClient();
        services.AddHttpClient<IExchangeRateService, PrivatBankExchangeRateService>();

        services.AddSingleton<ITelegramBotClient>(sp =>
        {
            var token = ConfigurationManager.AppSettings["Telegram:BotToken"];
            if (string.IsNullOrWhiteSpace(token))
            {
                throw new InvalidOperationException("Telegram bot token is missing");
            }
            return new TelegramBotClient(token);
        });

        services.AddSingleton<IExchangeRateReplyFormatter, ExchangeRateReplyFormatter>();
        services.AddSingleton<IUserRequestParser, UserRequestParser>();
        services.AddSingleton<IBotMessenger, BotMessenger>();

        services.AddSingleton<IReadOnlySet<string>>(_ => new HashSet<string>());
        services.AddSingleton<IUpdateHandler, UpdateHandler>();
        services.AddHostedService<BotHostedService>();
    })
    .Build();

try
{
    Log.Information("App starting...");
    await host.RunAsync();
    Log.Information("App is shutting down...");
}
catch (Exception ex)
{
    Log.Fatal(ex, "Unhandled exception occured.");
}
finally
{
    await Log.CloseAndFlushAsync();
}