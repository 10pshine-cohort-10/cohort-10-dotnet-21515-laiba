namespace TaskManagement.Application.Exceptions;

/// <summary>
/// Thrown when an authenticated caller is not allowed to perform an action (mapped to 403 Forbidden).
/// </summary>
public sealed class ForbiddenException : Exception
{
    public ForbiddenException(string message)
        : base(message)
    {
        ArgumentNullException.ThrowIfNull(message);
    }
}
