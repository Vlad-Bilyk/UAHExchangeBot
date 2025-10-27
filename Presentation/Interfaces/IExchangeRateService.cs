using Presentation.Models;

namespace Presentation.Interfaces;

/// <summary>
/// Provides methods to get exchange rates and available currencies.
/// </summary>
public interface IExchangeRateService
{
    /// <summary>
    /// Retrieves exchange rate for the specified currency and date.
    /// </summary>
    /// <param name="currency">Currency code (e.g., USD, EUR).</param>
    /// <param name="date">Date for which the rate is requested.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>An <see cref="ExchangeRateItem"/> with rate details, or null if data not found.</returns>
    Task<ExchangeRateItem?> GetExchangeRateItemAsync(string currency, DateOnly date, CancellationToken ct);

    /// <summary>
    /// Retrieves the set of all available currency codes supported by the service.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A set of currency codes.</returns>
    Task<HashSet<string>> GetAvailableCurrenciesAsync(CancellationToken ct);
}
