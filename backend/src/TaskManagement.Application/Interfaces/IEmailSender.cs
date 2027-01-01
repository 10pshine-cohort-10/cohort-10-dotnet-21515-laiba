using TaskManagement.Application.DTOs.Email;

namespace TaskManagement.Application.Interfaces;

/// <summary>
/// Delivers one email right away (SMTP in Infrastructure). Throws when delivery fails.
/// </summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}
