using Presentation.Services;

namespace Tests.Presentation;

public class UserRequestParserTests
{
    private readonly UserRequestParser _parser;
    private static readonly IReadOnlySet<string> _availableCurrencies = new HashSet<string>
    {
        "USD", "EUR", "PLN", "CHF", "GBP"
    };

    public UserRequestParserTests()
    {
        _parser = new UserRequestParser();
    }

    [Theory]
    [InlineData("usd 12.08.2025", "USD", 12, 8, 2025)]
    [InlineData("EUR 01.01.2020", "EUR", 1, 1, 2020)]
    [InlineData("  Pln   31.12.2023   ", "PLN", 31, 12, 2023)]
    public void Parse_ValidInput_ReturnsValidResult(string input, string expectedCurrency, int day, int month, int year)
    {
        // Arrange & Act
        var result = _parser.Parse(input, _availableCurrencies);

        // Assert
        Assert.True(result.IsValid);
        Assert.Equal(expectedCurrency, result.Currency);
        Assert.Equal(new DateOnly(year, month, day), result.Date);
        Assert.Null(result.ErrorMessage);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("USD")]
    [InlineData("12.08.2025")]
    [InlineData("EUR 12.08.2025 extra")]
    [InlineData("USD   ")]
    [InlineData("   12.08.2025   ")]
    public void Parse_InvalidTokenCount_ReturnsFormatError(string input)
    {
        // Arrange & Act
        var result = _parser.Parse(input, _availableCurrencies);

        // Assert
        Assert.False(result.IsValid);
        Assert.Equal(string.Empty, result.Currency);
        Assert.Equal(default, result.Date);
        Assert.Equal("Некоректний формат запиту. Використовуйте формат: USD 12.08.2025", result.ErrorMessage);
    }

    [Theory]
    [InlineData("USD1 12.08.2025", "USD1")]
    [InlineData("abc 01.01.2020", "ABC")]
    [InlineData("долар 31.12.2023", "ДОЛАР")]
    public void Parse_UnknownCurrency_ReturnsErrorWithStableList(string input, string displayedCurrency)
    {
        // Arrange
        var expectedErrorMessage = $"Невідома валюта: '{displayedCurrency}'. Доступні валюти: CHF, EUR, GBP, PLN, USD";

        // Act
        var result = _parser.Parse(input, _availableCurrencies);

        // Assert
        Assert.False(result.IsValid);
        Assert.Equal(displayedCurrency, result.Currency);
        Assert.Equal(default, result.Date);
        Assert.Equal(expectedErrorMessage, result.ErrorMessage);
    }

    [Theory]
    [InlineData("USD 12-08-2025")]
    [InlineData("USD 12/08/2025")]
    [InlineData("USD 2025.08.12")]
    [InlineData("USD ab.cd.efgh")]
    public void Parse_InvalidDateFormat_ReturnsDateFormatError(string input)
    {
        // Arrange & Act
        var result = _parser.Parse(input, _availableCurrencies);

        // Assert
        Assert.False(result.IsValid);
        Assert.Equal(default, result.Date);
        Assert.Equal("Некоректний формат дати. Використовуйте формат: dd.MM.yyyy (наприклад, 12.08.2025)", result.ErrorMessage);
    }

    [Fact]
    public void Parse_NonExistingDate_ReturnsDateFormatError()
    {
        // Arrange
        var input = "USD 33.12.2025";

        // Act
        var result = _parser.Parse(input, _availableCurrencies);

        // Assert
        Assert.False(result.IsValid);
        Assert.Equal(default, result.Date);
        Assert.Equal("Некоректний формат дати. Використовуйте формат: dd.MM.yyyy (наприклад, 12.08.2025)", result.ErrorMessage);
    }

    [Fact]
    public void Parse_FutureDate_ReturnsFutureDateError()
    {
        // Arrange
        var input = "USD 12.01.2040";

        // Act
        var result = _parser.Parse(input, _availableCurrencies);

        // Assert
        Assert.False(result.IsValid);
        Assert.Equal(new DateOnly(2040, 01, 12), result.Date);
        Assert.Equal("Неможливо отримати курс для майбутньої дати", result.ErrorMessage);
    }

    [Fact]
    public void Parse_BothCurrencyAndDateInvalid_ReturnsCurrencyErrorFirst()
    {
        // Arrange
        var input = "XYZ 99.99.9999";

        // Act
        var result = _parser.Parse(input, _availableCurrencies);

        // Assert
        Assert.False(result.IsValid);
        Assert.Equal("XYZ", result.Currency);
        Assert.Equal(default, result.Date);
        Assert.Equal("Невідома валюта: 'XYZ'. Доступні валюти: CHF, EUR, GBP, PLN, USD", result.ErrorMessage);
    }

    [Fact]
    public void Parse_NullInput_ThrowsArgumentNullException()
    {
        // Arrange
        string? input = null;

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            _parser.Parse(input!, _availableCurrencies));
    }

    [Fact]
    public void Parse_NullAvailableCurrencies_ThrowsArgumentNullException()
    {
        // Arrange
        IReadOnlySet<string>? availableCurrencies = null;

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            _parser.Parse("USD 12.08.2025", availableCurrencies!));
    }

    [Fact]
    public void Parse_EmptyCurriesSet_ThrowsInvalidOperationException()
    {
        // Arrange
        var availableCurrencies = new HashSet<string>();
        var input = "USD 12.08.2025";

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() =>
            _parser.Parse(input, availableCurrencies));

    }
}
