using TaskManagement.Application.DTOs.Auth;

namespace TaskManagement.Application.Interfaces;

/// <summary>
/// Writes and sends the account emails: the password reset link and the email change confirmation link.
/// Each method returns <c>true</c> when the email was queued for delivery, and <c>false</c> when nothing will
/// be sent: email is turned off (no SMTP host) or the queue refused it. Queued is not delivered: delivery
/// happens later, in the background.
/// </summary>
public interface IAccountEmailSender
{
    bool SendPasswordReset(AccountToken token);

    bool SendEmailChangeConfirmation(AccountToken token);
}
