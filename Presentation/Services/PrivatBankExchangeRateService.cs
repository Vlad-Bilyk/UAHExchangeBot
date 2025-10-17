using Presentation.Models;
using System.Globalization;
using System.Net.Http.Json;

namespace Presentation.Services;

public class PrivatBankExchangeRateService
{
    private const string _dateFormat = "dd.MM.yyyy";
    private readonly HttpClient _httpClient;

    public PrivatBankExchangeRateService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<ExchangeRateItem?> GetRateAsync(string currency, DateOnly date, CancellationToken ct)
    {
        var formattedDate = date.ToString(_dateFormat, CultureInfo.InvariantCulture);
        var url = $"https://api.privatbank.ua/p24api/exchange_rates?json&date={formattedDate}";

        var result = await _httpClient.GetFromJsonAsync<ExchangeRateResponse>(url, cancellationToken: ct);

        return result?.ExchangeRate?
            .FirstOrDefault(r => r.Currency?.Equals(currency, StringComparison.OrdinalIgnoreCase) == true);
    }

    public async Task<HashSet<string>> GetAvailableCurrenciesAsync(CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var formattedDate = today.ToString(_dateFormat, CultureInfo.InvariantCulture);
        var url = $"https://api.privatbank.ua/p24api/exchange_rates?json&date={formattedDate}";

        var dto = await _httpClient.GetFromJsonAsync<ExchangeRateResponse>(url, cancellationToken: ct);

        return dto?.ExchangeRate?
            .Select(r => r.Currency)
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c!.ToUpperInvariant())
            .ToHashSet() ?? [];
    }
}
