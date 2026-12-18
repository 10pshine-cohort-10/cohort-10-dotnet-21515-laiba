namespace TaskManagement.Application.Constants;

/// <summary>
/// Client-facing error messages, kept generic so they never leak internal details.
/// </summary>
public static class ErrorMessages
{
    public const string InvalidCredentials = "Invalid email or password.";
    public const string DuplicateEmail = "An account with this email already exists.";
}
