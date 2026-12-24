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

    /// <summary>Base route for task endpoints.</summary>
    public const string Tasks = "api/tasks";

    /// <summary>A single task, relative to <see cref="Tasks"/>.</summary>
    public const string TaskById = "{id:guid}";

    /// <summary>A task's status, relative to <see cref="Tasks"/>.</summary>
    public const string TaskStatus = "{id:guid}/status";

    /// <summary>Base route for category endpoints.</summary>
    public const string Categories = "api/categories";

    /// <summary>Health check endpoint.</summary>
    public const string Health = "/health";
}
