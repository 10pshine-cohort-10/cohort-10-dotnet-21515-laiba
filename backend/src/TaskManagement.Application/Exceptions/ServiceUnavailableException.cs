namespace TaskManagement.Application.Exceptions;

/// <summary>
/// Thrown when a request cannot be completed right now but can be repeated later (mapped to 503 Service
/// Unavailable).
/// </summary>
public sealed class ServiceUnavailableException : Exception
{
    public ServiceUnavailableException(string message)
        : base(message)
    {
        ArgumentNullException.ThrowIfNull(message);
    }
}
