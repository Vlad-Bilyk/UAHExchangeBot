namespace Presentation.Services;

/// <summary>
///  Provides a static catalog of currency codes and their Ukrainian display names.
/// </summary>
/// /// <remarks>
/// The list of currencies corresponds to those available in the PrivatBank API 
/// and is considered up to date as of 28.10.2025.
/// /// </remarks>
public static class CurrencyCatalog
{
    private static readonly Dictionary<string, string> _currenciesFullNamesUa = new()
    {
        ["AUD"] = "Австралійський долар",
        ["AZN"] = "Азербайджанський манат",
        ["BYN"] = "Білоруський рубль",
        ["CAD"] = "Канадський долар",
        ["CHF"] = "Швейцарський франк",
        ["CNY"] = "Китайський юань",
        ["CZK"] = "Чеська крона",
        ["DKK"] = "Данська крона",
        ["EUR"] = "Євро",
        ["GBP"] = "Фунт стерлінгів",
        ["GEL"] = "Грузинський ларі",
        ["HUF"] = "Угорський форинт",
        ["ILS"] = "Ізраїльський шекель",
        ["JPY"] = "Японська єна",
        ["KZT"] = "Казахстанський тенґе",
        ["MDL"] = "Молдовський лей",
        ["NOK"] = "Норвезька крона",
        ["PLN"] = "Польський злотий",
        ["SEK"] = "Шведська крона",
        ["SGD"] = "Сінгапурський долар",
        ["TMT"] = "Туркменський манат",
        ["TRY"] = "Турецька ліра",
        ["UAH"] = "Українська гривня",
        ["USD"] = "Долар США",
        ["UZS"] = "Узбецький сум",
        ["XAG"] = "Срібло (унція)",
        ["XAU"] = "Золото (унція)"
    };

    public static Dictionary<string, string> CurrenciesFullNamesUa
    {
        get
        {
            return _currenciesFullNamesUa;
        }
    }
}
