using Microsoft.Extensions.Logging;
using Moq;
using Presentation.Exceptions;
using Presentation.Interfaces;
using Presentation.Models;
using Presentation.Services;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace Tests.Presentation;

public class UpdateHandlerTests
{
    private readonly Mock<IExchangeRateService> _exchangeRateServiceMock;
    private readonly Mock<IExchangeRateReplyFormatter> _replyFormatterMock;
    private readonly Mock<IUserRequestParser> _userRequestParserMock;
    private readonly Mock<IBotMessenger> _botMessengerMock;
    private readonly Mock<ILogger<UpdateHandler>> _loggerMock;
    private readonly IReadOnlySet<string> _availableCurrencies;
    private readonly UpdateHandler _handler;
    private readonly CancellationToken _cancellationToken;

    public UpdateHandlerTests()
    {
        _exchangeRateServiceMock = new Mock<IExchangeRateService>(MockBehavior.Strict);
        _replyFormatterMock = new Mock<IExchangeRateReplyFormatter>(MockBehavior.Strict);
        _userRequestParserMock = new Mock<IUserRequestParser>(MockBehavior.Strict);
        _botMessengerMock = new Mock<IBotMessenger>(MockBehavior.Strict);
        _availableCurrencies = new HashSet<string> { "USD", "EUR" };
        _cancellationToken = CancellationToken.None;
        _loggerMock = new Mock<ILogger<UpdateHandler>>();

        _handler = new UpdateHandler(
            _exchangeRateServiceMock.Object,
            _replyFormatterMock.Object,
            _userRequestParserMock.Object,
            _availableCurrencies,
            _botMessengerMock.Object,
            _loggerMock.Object);
    }

    private static Update CreateTextUpdate(string? text, long chatId = 1)
    {
        return new Update
        {
            Message = new Message
            {
                Chat = new Chat { Id = chatId, Type = ChatType.Private },
                Text = text
            }
        };
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_NullExchangeRateService_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new UpdateHandler(null!, _replyFormatterMock.Object, _userRequestParserMock.Object,
            _availableCurrencies, _botMessengerMock.Object, _loggerMock.Object));
    }

    [Fact]
    public void Constructor_NullReplyFormatter_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new UpdateHandler(_exchangeRateServiceMock.Object, null!,
            _userRequestParserMock.Object, _availableCurrencies, _botMessengerMock.Object, _loggerMock.Object));
    }

    [Fact]
    public void Constructor_NullUserRequestParser_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new UpdateHandler(_exchangeRateServiceMock.Object, _replyFormatterMock.Object,
            null!, _availableCurrencies, _botMessengerMock.Object, _loggerMock.Object));
    }

    [Fact]
    public void Constructor_NullAvailableCurrencies_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new UpdateHandler(_exchangeRateServiceMock.Object, _replyFormatterMock.Object,
            _userRequestParserMock.Object, null!, _botMessengerMock.Object, _loggerMock.Object));
    }

    [Fact]
    public void Constructor_NullBotMessenger_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new UpdateHandler(_exchangeRateServiceMock.Object, _replyFormatterMock.Object,
            _userRequestParserMock.Object, _availableCurrencies, null!, _loggerMock.Object));
    }

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new UpdateHandler(_exchangeRateServiceMock.Object, _replyFormatterMock.Object,
            _userRequestParserMock.Object, _availableCurrencies, _botMessengerMock.Object, null!));
    }

    #endregion

    #region HandleUpdateAsync Tests

    [Fact]
    public async Task HandleUpdateAsync_MessageWithoutText_DoesNothing()
    {
        // Arrange
        var update = CreateTextUpdate(null);

        // Act
        await _handler.HandleUpdateAsync(null!, update, _cancellationToken);

        // Assert
        _botMessengerMock.Verify(
            m => m.SendAsync(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData("/start")]
    [InlineData("/START")]
    [InlineData("/Start")]
    [InlineData(" /start ")]
    public async Task HandleUpdateAsync_StartCommand_SendsWelcomeMessage(string command)
    {
        // Arrange
        var chatId = 123L;
        var update = CreateTextUpdate(command, chatId);

        _botMessengerMock.Setup(m => m.SendAsync(chatId,
            It.Is<string>(s => s.Contains("Надішліть запит у форматі") && s.Contains("USD")),
            It.Is<CancellationToken>(c => c == _cancellationToken)))
            .Returns(Task.CompletedTask);

        // Act
        await _handler.HandleUpdateAsync(null!, update, _cancellationToken);

        // Assert
        _botMessengerMock.Verify(m => m.SendAsync(chatId,
            It.Is<string>(s => s.Contains("Надішліть запит у форматі") && s.Contains("USD")),
            It.Is<CancellationToken>(c => c == _cancellationToken)),
            Times.Once);

        _exchangeRateServiceMock.VerifyNoOtherCalls();
        _userRequestParserMock.VerifyNoOtherCalls();
        _replyFormatterMock.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("/curr")]
    [InlineData("/CURR")]
    [InlineData("/Curr")]
    [InlineData(" /curr ")]
    public async Task HandleUpdateAsync_CurrCommand_SendsCurrenciesList(string command)
    {
        // Arrange
        var chatId = 123L;
        var update = CreateTextUpdate(command, chatId);

        _botMessengerMock.Setup(m => m.SendAsync(chatId,
            It.Is<string>(s => s.Contains("Доступні валюти") && s.Contains("USD - Долар США")),
            It.Is<CancellationToken>(c => c == _cancellationToken)))
            .Returns(Task.CompletedTask);

        // Act
        await _handler.HandleUpdateAsync(null!, update, _cancellationToken);

        // Assert
        _botMessengerMock.Verify(m => m.SendAsync(chatId,
            It.Is<string>(s => s.Contains("Доступні валюти") && s.Contains("USD - Долар США")),
            It.Is<CancellationToken>(c => c == _cancellationToken)),
            Times.Once);

        _exchangeRateServiceMock.VerifyNoOtherCalls();
        _userRequestParserMock.VerifyNoOtherCalls();
        _replyFormatterMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleUpdateAsync_InvalidRequest_SendsErrorMessage()
    {
        // Arrange
        var chatId = 123L;
        var update = CreateTextUpdate("invalid input", chatId);
        var parseResult = new UserRequestParseResult
        (
            IsValid: false,
            Currency: string.Empty,
            Date: default,
            ErrorMessage: "Некоректний формат запиту. Використовуйте формат: USD 12.08.2025"
        );

        _userRequestParserMock
            .Setup(p => p.Parse(update.Message!.Text!, _availableCurrencies))
            .Returns(parseResult);

        _botMessengerMock
            .Setup(m => m.SendAsync(chatId,
                It.Is<string>(s => s == parseResult.ErrorMessage),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        await _handler.HandleUpdateAsync(null!, update, _cancellationToken);

        // Assert
        _botMessengerMock.Verify(m => m.SendAsync(chatId,
            parseResult.ErrorMessage!,
            It.Is<CancellationToken>(c => c == _cancellationToken)),
            Times.Once);

        _userRequestParserMock.Verify(p => p.Parse(update.Message!.Text!, _availableCurrencies), Times.Once);
    }

    [Fact]
    public async Task HandleUpdateAsync_ValidInputButNoRate_SendsNotFoundMessage()
    {
        // Arrange
        var chatId = 123L;
        var date = new DateOnly(2025, 10, 20);
        const string currency = "USD";
        var update = CreateTextUpdate("USD 20.10.2025", chatId);

        var parseResult = new UserRequestParseResult
        (
            IsValid: true,
            Currency: currency,
            Date: date,
            ErrorMessage: null
        );

        _userRequestParserMock
            .Setup(p => p.Parse(update.Message!.Text!, _availableCurrencies))
            .Returns(parseResult);

        _exchangeRateServiceMock
            .Setup(s => s.GetExchangeRateItemAsync(currency, date, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ExchangeRateItem?)null);

        _botMessengerMock
            .Setup(m => m.SendAsync(chatId,
                It.Is<string>(s => s.Contains("не знайдені")),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        await _handler.HandleUpdateAsync(null!, update, _cancellationToken);

        // Assert
        _botMessengerMock.Verify(m => m.SendAsync(chatId,
            It.Is<string>(s => s.Contains("не знайдені")),
            It.Is<CancellationToken>(c => c == _cancellationToken)),
            Times.Once);

        _exchangeRateServiceMock.Verify(s => s.GetExchangeRateItemAsync(currency, date, _cancellationToken), Times.Once);
        _userRequestParserMock.Verify(p => p.Parse(update.Message!.Text!, _availableCurrencies), Times.Once);
    }

    [Fact]
    public async Task HandleUpdateAsync_ValidInput_RateFound_FormatsAndSends()
    {
        // Arrange
        var chatId = 100L;
        var date = new DateOnly(2025, 10, 20);
        const string currency = "EUR";
        var update = CreateTextUpdate("EUR 20.10.2025", chatId);

        var parseResult = new UserRequestParseResult
        (
            IsValid: true,
            Currency: currency,
            Date: date,
            ErrorMessage: null
        );

        var rate = new ExchangeRateItem
        {
            BaseCurrency = "UAH",
            Currency = currency,
            SaleRateNB = 48.11m,
            PurchaseRateNB = 48.11m
        };

        const string formatted =
            $"Курс EUR - UAH на 20.10.2025:\n\n" +
            "Курс ПриватБанку:\n" +
            "Дані відсутні.\n\n" +
            "Офіційний курс НБУ:\n" +
            "Покупка: 48,11 ₴\nПродаж: 48,11 ₴\n";

        _userRequestParserMock
            .Setup(p => p.Parse(update.Message!.Text!, _availableCurrencies))
            .Returns(parseResult);

        _exchangeRateServiceMock
            .Setup(s => s.GetExchangeRateItemAsync(currency, date, It.IsAny<CancellationToken>()))
            .ReturnsAsync(rate);

        _replyFormatterMock
            .Setup(f => f.Format(currency, date, rate))
            .Returns(formatted);

        _botMessengerMock
            .Setup(m => m.SendAsync(chatId,
                It.Is<string>(s => s == formatted),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        await _handler.HandleUpdateAsync(null!, update, _cancellationToken);

        // Assert
        _exchangeRateServiceMock.Verify(s => s.GetExchangeRateItemAsync(currency, date, _cancellationToken), Times.Once);
        _replyFormatterMock.Verify(f => f.Format(currency, date, rate), Times.Once);
        _botMessengerMock.Verify(m => m.SendAsync(chatId, formatted, It.Is<CancellationToken>(c => c == _cancellationToken)), Times.Once);
        _userRequestParserMock.Verify(p => p.Parse(update.Message!.Text!, _availableCurrencies), Times.Once);
    }

    [Fact]
    public async Task HandleUpdateAsync_ServiceUnavailable_SendServiceUnavailableMessage()
    {
        // Arrange
        var chatId = 100L;
        var update = CreateTextUpdate("EUR 20.10.2025", chatId);
        var date = new DateOnly(2025, 10, 20);
        const string currency = "EUR";

        var parseResult = new UserRequestParseResult
        (
            IsValid: true,
            Currency: currency,
            Date: date,
            ErrorMessage: null
        );

        _userRequestParserMock
            .Setup(p => p.Parse(update.Message!.Text!, _availableCurrencies))
            .Returns(parseResult);

        _exchangeRateServiceMock
            .Setup(s => s.GetExchangeRateItemAsync(currency, date, It.IsAny<CancellationToken>()))
            .Throws(new ApiUnavailableException("PrivatBank API is unavailable."));

        _botMessengerMock
            .Setup(m => m.SendAsync(chatId,
                It.Is<string>(s => s.Contains("Наразі сервіс не доступний.")),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        await _handler.HandleUpdateAsync(null!, update, _cancellationToken);

        // Assert
        _botMessengerMock.Verify(m => m.SendAsync(chatId,
            It.Is<string>(s => s.Contains("Наразі сервіс не доступний.")),
            It.Is<CancellationToken>(c => c == _cancellationToken)),
            Times.Once);

        _exchangeRateServiceMock.Verify(s => s.GetExchangeRateItemAsync(currency, date, _cancellationToken), Times.Once);
        _userRequestParserMock.Verify(p => p.Parse(update.Message!.Text!, _availableCurrencies), Times.Once);
    }

    #endregion
}
