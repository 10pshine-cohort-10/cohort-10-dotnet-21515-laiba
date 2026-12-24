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

    /// <summary>Forgot-password endpoint, relative to <see cref="Auth"/>.</summary>
    public const string ForgotPassword = "forgot-password";

    /// <summary>Reset-password endpoint, relative to <see cref="Auth"/>.</summary>
    public const string ResetPassword = "reset-password";

    /// <summary>Email change confirmation endpoint, relative to <see cref="Auth"/>.</summary>
    public const string ConfirmEmailChange = "confirm-email-change";

    /// <summary>Base route for user endpoints.</summary>
    public const string Users = "api/users";

    /// <summary>Current-user endpoint, relative to <see cref="Users"/>.</summary>
    public const string CurrentUser = "me";

    /// <summary>A user's role, relative to <see cref="Users"/>.</summary>
    public const string UserRole = "{id:guid}/role";

    /// <summary>Base route for the signed-in user's own profile.</summary>
    public const string Profile = "api/profile";

    /// <summary>Profile picture, relative to <see cref="Profile"/>.</summary>
    public const string ProfileAvatar = "avatar";

    /// <summary>Password change, relative to <see cref="Profile"/>.</summary>
    public const string ProfilePassword = "password";

    /// <summary>Email change request, relative to <see cref="Profile"/>.</summary>
    public const string ProfileEmail = "email";

    /// <summary>Stored profile pictures; must match <c>AvatarRules.UrlPrefix</c>.</summary>
    public const string Avatars = "api/avatars";

    /// <summary>One profile picture by file name, relative to <see cref="Avatars"/>.</summary>
    public const string AvatarByFileName = "{fileName}";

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
