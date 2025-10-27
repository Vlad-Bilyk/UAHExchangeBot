using Microsoft.Extensions.Logging;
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
    private readonly ILogger<PrivatBankExchangeRateService> _logger;

    public PrivatBankExchangeRateService(HttpClient httpClient, ILogger<PrivatBankExchangeRateService> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public async Task<ExchangeRateItem?> GetExchangeRateItemAsync(string currency, DateOnly date, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(currency))
        {
            throw new ArgumentNullException(nameof(currency));
        }

        _logger.LogInformation("Requesting rate: Currency={Currency}, Date={Date}", currency, date);

        var rate = await GetExchangeRateAsync(date, ct)
            ?? throw new ApiUnavailableException("PrivatBank API is unavailable.");

        var item = rate?.ExchangeRate?
            .FirstOrDefault(r => r.Currency?.Equals(currency, StringComparison.OrdinalIgnoreCase) == true);

        if (item == null)
        {
            _logger.LogWarning("Rate not found in response: Currency={Currency}, Date={Date}", currency, date);
        }
        else
        {
            _logger.LogInformation("Rate found in response: Currency={Currency}, Date={Date}", currency, date);
        }

        return item;
    }

    /// <inheritdoc/>
    public async Task<HashSet<string>> GetAvailableCurrenciesAsync(CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        _logger.LogDebug("Loading available currencies for Date={Date}", today);

        var rate = await GetExchangeRateAsync(today, ct)
            ?? throw new ApiUnavailableException("PrivatBank API is unavailable.");

        var currencies = rate?.ExchangeRate?
            .Select(r => r.Currency)
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c!.ToUpperInvariant())
            .ToHashSet() ?? [];

        _logger.LogInformation("PrivatBank responded with {Count} currencies", currencies.Count);
        return currencies;
    }

    private async Task<ExchangeRateResponse?> GetExchangeRateAsync(DateOnly date, CancellationToken ct)
    {
        var formattedDate = date.ToString(_dateFormat, CultureInfo.InvariantCulture);
        var url = $"https://api.privatbank.ua/p24api/exchange_rates?json&date={formattedDate}";
        _logger.LogInformation("Calling PrivatBank API for Date={Date}", date);

        try
        {
            var response = await _httpClient.GetFromJsonAsync<ExchangeRateResponse>(url, cancellationToken: ct);
            if (response is null)
            {
                _logger.LogWarning("Received null response from PrivatBank API for Date={Date}", date);
            }
            return response;
        }
        catch (OperationCanceledException ex)
        {
            _logger.LogWarning(ex, "PrivatBank request canceled: Date={Date}", date);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "PrivatBank request failed for Date={Date}", date);
            return null;
        }
    }
}
