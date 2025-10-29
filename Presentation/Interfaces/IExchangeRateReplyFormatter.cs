using Presentation.Models;

namespace Presentation.Interfaces;

/// <summary>
/// Formats exchange rate data into a user-readable message.
/// </summary>
public interface IExchangeRateReplyFormatter
{
    /// <summary>
    /// Creates a formatted text message with currency, date, and rate information.
    /// </summary>
    /// <param name="currency">Currency code (e.g., USD, EUR).</param>
    /// <param name="date">Date of the exchange rate.</param>
    /// <param name="rate">Exchange rate data.</param>
    /// <returns>A formatted string for user display.</returns>
    string Format(string currency, DateOnly date, ExchangeRateItem rate);
}
