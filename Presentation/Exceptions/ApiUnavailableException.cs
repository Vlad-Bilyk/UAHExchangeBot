namespace Presentation.Exceptions;

public class ApiUnavailableException : Exception
{
    public ApiUnavailableException(string message)
        : base(message)
    { }

    public ApiUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    { }
}
