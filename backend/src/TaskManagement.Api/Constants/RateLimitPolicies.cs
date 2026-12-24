namespace TaskManagement.Api.Constants;

/// <summary>
/// Names of the rate limiting policies registered at startup.
/// </summary>
public static class RateLimitPolicies
{
    /// <summary>Limits login attempts per client IP address.</summary>
    public const string Login = "Login";

    /// <summary>Limits registration attempts per client IP address.</summary>
    public const string Register = "Register";

    /// <summary>
    /// Limits password reset, email change and password change requests per client IP address; they share one
    /// budget.
    /// </summary>
    public const string AccountSecurity = "AccountSecurity";
}
