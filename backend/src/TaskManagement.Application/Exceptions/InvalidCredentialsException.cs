using TaskManagement.Application.Constants;

namespace TaskManagement.Application.Exceptions;

/// <summary>
/// Thrown when a login attempt fails (mapped to 401 Unauthorized).
/// Always carries the same generic message so callers cannot tell whether the email exists.
/// </summary>
public sealed class InvalidCredentialsException : Exception
{
    public InvalidCredentialsException()
        : base(ErrorMessages.InvalidCredentials)
    {
    }
}
