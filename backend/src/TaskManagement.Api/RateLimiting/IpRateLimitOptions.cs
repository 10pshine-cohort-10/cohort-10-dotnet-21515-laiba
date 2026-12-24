using System.ComponentModel.DataAnnotations;

namespace TaskManagement.Api.RateLimiting;

/// <summary>
/// How many requests one client IP address may make per time window. Login, registration and the account
/// security operations each have their own configuration section.
/// </summary>
public sealed class IpRateLimitOptions
{
    /// <summary>Configuration section of the login limit.</summary>
    public const string LoginSectionName = "LoginRateLimit";

    /// <summary>Configuration section of the registration limit.</summary>
    public const string RegisterSectionName = "RegisterRateLimit";

    /// <summary>Configuration section of the account security limit.</summary>
    public const string AccountSecuritySectionName = "AccountSecurityRateLimit";

    /// <summary>Attempts allowed per window, successful or not.</summary>
    [Range(1, int.MaxValue)]
    public int PermitLimit { get; init; }

    /// <summary>Length of the window in seconds.</summary>
    [Range(1, 86400)]
    public int WindowSeconds { get; init; }
}
