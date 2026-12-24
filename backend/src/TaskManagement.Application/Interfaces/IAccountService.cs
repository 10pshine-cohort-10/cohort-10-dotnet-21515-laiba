using TaskManagement.Application.DTOs.Auth;

namespace TaskManagement.Application.Interfaces;

/// <summary>
/// Account recovery and email confirmation through emailed, single-use links.
/// </summary>
public interface IAccountService
{
    /// <summary>
    /// Emails a reset link if the account exists. Behaves the same either way, so the response never reveals
    /// whether an email is registered.
    /// </summary>
    Task RequestPasswordResetAsync(ForgotPasswordRequest request, CancellationToken cancellationToken);

    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken);

    Task ConfirmEmailChangeAsync(ConfirmEmailChangeRequest request, CancellationToken cancellationToken);
}
