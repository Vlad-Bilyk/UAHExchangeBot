using Presentation.Models;

namespace Presentation.Interfaces;

/// <summary>
/// Parses user text input into structured data representing currency and date requests.
/// </summary>
public interface IUserRequestParser
{
    /// <summary>
    /// Parses the user input to extract the currency code and date.
    /// </summary>
    /// <param name="input">User message containing currency and date.</param>
    /// <param name="availableCurrencies">Set of available currency codes.</param>
    /// <returns>A <see cref="UserRequestParseResult"/> object containing parsed values or error information.</returns>
    UserRequestParseResult Parse(string input, IReadOnlySet<string> availableCurrencies);
}
