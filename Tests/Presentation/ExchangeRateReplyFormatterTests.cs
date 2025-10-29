using Presentation.Models;
using Presentation.Services;

namespace Tests.Presentation;

public class ExchangeRateReplyFormatterTests
{
    private readonly DateOnly _dateOnly = new(2025, 8, 12);
    private readonly ExchangeRateReplyFormatter _formatter;
    private const string _date = "12.08.2025";

    public ExchangeRateReplyFormatterTests()
    {
        _formatter = new ExchangeRateReplyFormatter();
    }

    [Fact]
    public void Format_WhenAllRatesAvailable_ReturnsExpectedString()
    {
        // Arrange
        var currency = "USD";
        var rate = new ExchangeRateItem
        {
            Currency = currency,
            PurchaseRate = 39.90m,
            SaleRate = 40.40m,
            PurchaseRateNB = 39.50m,
            SaleRateNB = 39.60m
        };

        var expected =
            $"Курс {currency} - UAH на {_date}:\n\n" +
            "Курс ПриватБанку:\n" +
            "Покупка: 39,90 ₴\nПродаж: 40,40 ₴\n\n" +
            "Офіційний курс НБУ:\n" +
            "Покупка: 39,50 ₴\nПродаж: 39,60 ₴\n";

        // Act
        var result = _formatter.Format(currency, _dateOnly, rate);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void Format_WhenOnlyPrivatBankRatesAvailable_ReturnsWithoutNbuRates()
    {
        // Arrange
        var currency = "EUR";
        var rate = new ExchangeRateItem
        {
            Currency = currency,
            PurchaseRate = 42.10m,
            SaleRate = 42.70m,
            PurchaseRateNB = null,
            SaleRateNB = null
        };

        var expected =
            $"Курс {currency} - UAH на {_date}:\n\n" +
            "Курс ПриватБанку:\n" +
            "Покупка: 42,10 ₴\nПродаж: 42,70 ₴\n\n" +
            "Офіційний курс НБУ:\n" +
            "Дані відсутні.";

        // Act
        var result = _formatter.Format(currency, _dateOnly, rate);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void Format_WhenOnlyNbuRatesAvailable_ReturnsWithoutPrivatRates()
    {
        // Arrange
        var currency = "PLN";
        var rate = new ExchangeRateItem
        {
            Currency = currency,
            PurchaseRateNB = 39.10m,
            SaleRateNB = 39.20m
        };

        // Act
        var result = _formatter.Format(currency, _dateOnly, rate);

        // Assert
        var expected =
            $"Курс {currency} - UAH на {_date}:\n\n" +
            "Курс ПриватБанку:\n" +
            "Дані відсутні.\n\n" +
            "Офіційний курс НБУ:\n" +
            "Покупка: 39,10 ₴\nПродаж: 39,20 ₴\n";

        Assert.Equal(expected, result);
    }

    [Fact]
    public void Format_WhenNoRatesAvailable_ReturnsMissingDataInBothBlocks()
    {
        // Arrange
        var currency = "GBP";
        var rate = new ExchangeRateItem();

        // Act
        var result = _formatter.Format(currency, _dateOnly, rate);

        // Assert
        var expected =
            $"Курс {currency} - UAH на {_date}:\n\n" +
            "Курс ПриватБанку:\n" +
            "Дані відсутні.\n\n" +
            "Офіційний курс НБУ:\n" +
            "Дані відсутні.";

        Assert.Equal(expected, result);
    }

    [Fact]
    public void Format_WhenCurrencyIsNull_ThrowsArgumentNullException()
    {
        // Arrange
        string currency = null!;
        var rate = new ExchangeRateItem();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            _formatter.Format(currency, _dateOnly, rate));
    }

    [Fact]
    public void Format_WhenRateIsNull_ThrowsArgumentNullException()
    {
        // Arrange
        var currency = "USD";
        ExchangeRateItem rate = null!;

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            _formatter.Format(currency, _dateOnly, rate));
    }
}
