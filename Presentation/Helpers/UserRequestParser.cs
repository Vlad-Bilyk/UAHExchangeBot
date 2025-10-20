using Presentation.Models;
using System.Globalization;

namespace Presentation.Helpers;

public static class UserRequestParser
{
    private const string _dateFormat = "dd.MM.yyyy";

    public static ParseResult Parse(string input, IReadOnlySet<string> availableCurrencies)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(availableCurrencies);

        var parts = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2)
        {
            return new(IsValid: false,
                Currency: string.Empty, Date: default,
                ErrorMessage: "Некоректний формат запиту. Використовуйте формат: USD 12.08.2025");
        }

        var currency = parts[0].ToUpperInvariant();
        if (!availableCurrencies.Contains(currency))
        {
            return new(IsValid: false,
                Currency: currency, Date: default,
                ErrorMessage: $"Невідома валюта: '{currency}'. Доступні валюти: {string.Join(", ", availableCurrencies.OrderBy(x => x))}");
        }

        if (!DateOnly.TryParseExact(parts[1], _dateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return new(IsValid: false,
                Currency: string.Empty, Date: date,
                ErrorMessage: $"Некоректний формат дати. Використовуйте формат: {_dateFormat} (наприклад, 12.08.2025)");
        }

        return new(IsValid: true, Currency: currency, Date: date, ErrorMessage: null);
    }
}
