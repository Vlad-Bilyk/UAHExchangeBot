using Presentation.Exceptions;
using Presentation.Interfaces;
using Presentation.Models;
using System.Globalization;
using System.Net.Http.Json;

namespace Presentation.Services;

/// <summary>
/// Provides methods to retrieve and manage currency exchange rates from PrivatBank API.
/// </summary>
public class PrivatBankExchangeRateService : IExchangeRateService
{
    private const string _dateFormat = "dd.MM.yyyy";
    private readonly HttpClient _httpClient;

    public PrivatBankExchangeRateService(HttpClient httpClient)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    /// <inheritdoc/>
    public async Task<ExchangeRateItem?> GetExchangeRateItemAsync(string currency, DateOnly date, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(currency))
        {
            throw new ArgumentNullException(nameof(currency));
        }

        var rate = await GetExchangeRateAsync(date, ct)
            ?? throw new ApiUnavailableException("PrivatBank API is unavailable.");

        return rate?.ExchangeRate?
            .FirstOrDefault(r => r.Currency?.Equals(currency, StringComparison.OrdinalIgnoreCase) == true);
    }

    /// <inheritdoc/>
    public async Task<HashSet<string>> GetAvailableCurrenciesAsync(CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var rate = await GetExchangeRateAsync(today, ct)
            ?? throw new ApiUnavailableException("PrivatBank API is unavailable.");

        return rate?.ExchangeRate?
            .Select(r => r.Currency)
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c!.ToUpperInvariant())
            .ToHashSet() ?? [];
    }

    private async Task<ExchangeRateResponse?> GetExchangeRateAsync(DateOnly date, CancellationToken ct)
    {
        var formattedDate = date.ToString(_dateFormat, CultureInfo.InvariantCulture);
        var url = $"https://api.privatbank.ua/p24api/exchange_rates?json&date={formattedDate}";
        try
        {
            return await _httpClient.GetFromJsonAsync<ExchangeRateResponse>(url, cancellationToken: ct);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
