namespace TaskManagement.Infrastructure.Email;

/// <summary>
/// The SMTP server account emails are sent through. Set the values with dotnet user-secrets or environment
/// variables (Smtp__Host, Smtp__Password, ...), never in appsettings files. While <see cref="Host"/> is empty,
/// no email is sent and each attempt is logged as a failure.
/// </summary>
public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";

    public const int DefaultPort = 587;

    public string Host { get; set; } = string.Empty;

    public int Port { get; set; } = DefaultPort;

    /// <summary>
    /// Requires TLS (STARTTLS) for the connection. It may only be off for a mail catcher on this machine.
    /// </summary>
    public bool EnableSsl { get; set; } = true;

    public string SenderEmail { get; set; } = string.Empty;

    public string SenderName { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host);
}
