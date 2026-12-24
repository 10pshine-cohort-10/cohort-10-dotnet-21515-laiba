namespace TaskManagement.Application.Constants;

/// <summary>
/// What an uploaded profile picture must be, and where it is served from.
/// </summary>
public static class AvatarRules
{
    public const long MaxBytes = 2 * 1024 * 1024;
    public const int MinDimension = 64;
    public const int MaxDimension = 4096;

    /// <summary>The URL path avatars are served under; must match the API's avatar route.</summary>
    public const string UrlPrefix = "/api/avatars/";

    public static string? UrlFor(string? fileName) => fileName is null ? null : UrlPrefix + fileName;
}
