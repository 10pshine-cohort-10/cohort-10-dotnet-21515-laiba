namespace TaskManagement.Application.Exceptions;

/// <summary>
/// Thrown when a request conflicts with existing data (mapped to 409 Conflict).
/// </summary>
public sealed class ConflictException : Exception
{
    public ConflictException(string message)
        : base(message)
    {
        ArgumentNullException.ThrowIfNull(message);
    }

    public ConflictException(string message, Exception innerException)
        : base(message, innerException)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(innerException);
    }
}
