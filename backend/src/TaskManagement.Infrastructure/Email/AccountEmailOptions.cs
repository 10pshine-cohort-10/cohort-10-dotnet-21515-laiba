using System.ComponentModel.DataAnnotations;

namespace TaskManagement.Infrastructure.Email;

/// <summary>
/// Settings for the password reset and email change emails.
/// </summary>
public sealed class AccountEmailOptions
{
    public const string SectionName = "AccountEmails";

    public const int DefaultTokenLifetimeMinutes = 30;

    /// <summary>
    /// The front-end's address, such as https://tasks.example.com. Links in emails are built from this value
    /// only, never from the request's Host header, which a client can forge.
    /// </summary>
    [Required]
    public string FrontendBaseUrl { get; set; } = string.Empty;

    /// <summary>How long a reset or email change link works.</summary>
    [Range(5, 1440)]
    public int TokenLifetimeMinutes { get; set; } = DefaultTokenLifetimeMinutes;
}
