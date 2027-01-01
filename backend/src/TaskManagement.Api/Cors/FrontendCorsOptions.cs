namespace TaskManagement.Api.Cors;

/// <summary>
/// The browser origins (scheme, host and port) whose front-end may call the API from another origin.
/// </summary>
public sealed class FrontendCorsOptions
{
    /// <summary>Configuration section of the allowed origins.</summary>
    public const string SectionName = "Cors";

    /// <summary>
    /// Exact origins such as <c>http://localhost:5173</c>. Empty means no cross-origin access.
    /// </summary>
    public string[] AllowedOrigins { get; init; } = [];
}
