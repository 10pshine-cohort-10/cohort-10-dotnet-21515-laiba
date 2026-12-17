using System.ComponentModel.DataAnnotations;

namespace TaskManagement.Api.RateLimiting;

/// <summary>
/// How many login attempts one client IP address may make per time window.
/// </summary>
public sealed class LoginRateLimitOptions
{
    /// <summary>Configuration section the options are bound from.</summary>
    public const string SectionName = "LoginRateLimit";

    /// <summary>Attempts allowed per window, successful or not.</summary>
    [Range(1, int.MaxValue)]
    public int PermitLimit { get; init; } = 10;

    /// <summary>Length of the window in seconds.</summary>
    [Range(1, 86400)]
    public int WindowSeconds { get; init; } = 60;
}
