namespace Presentation.Models;

/// <summary>
/// Represents a full response from PrivatBank exchange rate API.
/// </summary>
public class ExchangeRateResponse
{
    public string? Date { get; set; }
    public string? Bank { get; set; }
    public int? BaseCurrency { get; set; }
    public string? BaseCurrencyLit { get; set; }
    public List<ExchangeRateItem>? ExchangeRate { get; set; }
}
