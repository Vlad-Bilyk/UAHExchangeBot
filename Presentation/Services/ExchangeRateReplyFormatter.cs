using Presentation.Interfaces;
using Presentation.Models;
using System.Text;

namespace Presentation.Services;

/// <summary>
/// Formats exchange rate information into a user-friendly text message.
/// </summary>
public class ExchangeRateReplyFormatter : IExchangeRateReplyFormatter
{
    private const string _dateFormat = "dd.MM.yyyy";

    /// <inheritdoc/>
    public string Format(string currency, DateOnly date, ExchangeRateItem rate)
    {
        ArgumentNullException.ThrowIfNull(currency);
        ArgumentNullException.ThrowIfNull(rate);

        var formattedDate = date.ToString(_dateFormat);
        StringBuilder reply = new($"Курс {currency} - UAH на {formattedDate}:\n\n");

        reply.Append("Курс ПриватБанку:\n");
        if (rate.PurchaseRate.HasValue && rate.SaleRate.HasValue)
        {
            reply.Append($"Покупка: {rate.PurchaseRate:F2} ₴\nПродаж: {rate.SaleRate:F2} ₴\n\n");
        }
        else
        {
            reply.Append("Дані відсутні.\n\n");
        }

        reply.Append("Офіційний курс НБУ:\n");
        if (rate.PurchaseRateNB.HasValue && rate.SaleRateNB.HasValue)
        {
            reply.Append($"Покупка: {rate.PurchaseRateNB:F2} ₴\nПродаж: {rate.SaleRateNB:F2} ₴\n");
        }
        else
        {
            reply.Append("Дані відсутні.");
        }

        return reply.ToString();
    }
}
