namespace TaskManagement.Api.Constants;

/// <summary>
/// Route templates for the API controllers and endpoints.
/// </summary>
public static class ApiRoutes
{
    /// <summary>Base route for authentication endpoints.</summary>
    public const string Auth = "api/auth";

    /// <summary>Registration endpoint, relative to <see cref="Auth"/>.</summary>
    public const string Register = "register";

    /// <summary>Login endpoint, relative to <see cref="Auth"/>.</summary>
    public const string Login = "login";

    /// <summary>Base route for user endpoints.</summary>
    public const string Users = "api/users";

    /// <summary>Current-user endpoint, relative to <see cref="Users"/>.</summary>
    public const string CurrentUser = "me";

    /// <summary>Health check endpoint.</summary>
    public const string Health = "/health";
}
