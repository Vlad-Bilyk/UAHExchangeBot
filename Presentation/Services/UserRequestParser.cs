using Presentation.Interfaces;
using Presentation.Models;
using System.Globalization;

namespace Presentation.Services;

/// <summary>
/// Parses user input to extract currency code and date for exchange rate queries.
/// </summary>
public class UserRequestParser : IUserRequestParser
{
    private const int _expectedOnlyCurrencyPart = 1;
    private const int _expectedCurrencyAndDateParts = 2;
    private const string _dateFormat = "dd.MM.yyyy";

    /// <inheritdoc/>
    public UserRequestParseResult Parse(string input, IReadOnlySet<string> availableCurrencies)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(availableCurrencies);

        if (availableCurrencies.Count == 0)
        {
            throw new InvalidOperationException("The set of available currencies cannot be empty.");
        }

        var parts = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != _expectedOnlyCurrencyPart && parts.Length != _expectedCurrencyAndDateParts)
        {
            return new(IsValid: false,
                Currency: string.Empty, Date: default,
                ErrorMessage: "Некоректний формат запиту. Використовуйте формат: \"USD 12.08.2025\" або \"USD\"");
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var currency = parts[0].ToUpperInvariant();

        if (availableCurrencies.Contains(currency) && parts.Length == _expectedOnlyCurrencyPart)
        {
            return new(IsValid: true, Currency: currency, Date: today, ErrorMessage: null);
        }
        else if (!availableCurrencies.Contains(currency))
        {
            return new(IsValid: false,
                Currency: currency, Date: default,
                ErrorMessage: $"Невідома валюта: '{currency}'. Доступні валюти: {string.Join(", ", availableCurrencies.OrderBy(x => x))}\n" +
                "Надішліть /curr, щоб отримати детальну інформацію.");
        }

        if (!DateOnly.TryParseExact(parts[1], _dateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return new(IsValid: false,
                Currency: currency, Date: date,
                ErrorMessage: $"Некоректний формат дати. Використовуйте формат: {_dateFormat} (наприклад, 12.08.2025)");
        }

        if (date > today)
        {
            return new(IsValid: false,
                Currency: currency, Date: date,
                ErrorMessage: "Неможливо отримати курс для майбутньої дати");
        }

        return new(IsValid: true, Currency: currency, Date: date, ErrorMessage: null);
    }
}
