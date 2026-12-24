using TaskManagement.Application.DTOs.Auth;

namespace TaskManagement.Application.Interfaces;

/// <summary>
/// Writes and sends the account emails: the password reset link and the email change confirmation link.
/// </summary>
public interface IAccountEmailSender
{
    void SendPasswordReset(AccountToken token);

    void SendEmailChangeConfirmation(AccountToken token);
}
