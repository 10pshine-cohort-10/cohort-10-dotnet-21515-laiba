using FluentValidation;
using FluentValidation.Results;
using Microsoft.Extensions.Logging;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Application.Interfaces;

namespace TaskManagement.Application.Services;

public sealed class AccountService : IAccountService
{
    private readonly IIdentityService _identityService;
    private readonly IAccountEmailSender _accountEmails;
    private readonly IValidator<ForgotPasswordRequest> _forgotValidator;
    private readonly IValidator<ResetPasswordRequest> _resetValidator;
    private readonly IValidator<ConfirmEmailChangeRequest> _confirmValidator;
    private readonly ILogger<AccountService> _logger;

    public AccountService(
        IIdentityService identityService,
        IAccountEmailSender accountEmails,
        IValidator<ForgotPasswordRequest> forgotValidator,
        IValidator<ResetPasswordRequest> resetValidator,
        IValidator<ConfirmEmailChangeRequest> confirmValidator,
        ILogger<AccountService> logger)
    {
        ArgumentNullException.ThrowIfNull(identityService);
        ArgumentNullException.ThrowIfNull(accountEmails);
        ArgumentNullException.ThrowIfNull(forgotValidator);
        ArgumentNullException.ThrowIfNull(resetValidator);
        ArgumentNullException.ThrowIfNull(confirmValidator);
        ArgumentNullException.ThrowIfNull(logger);

        _identityService = identityService;
        _accountEmails = accountEmails;
        _forgotValidator = forgotValidator;
        _resetValidator = resetValidator;
        _confirmValidator = confirmValidator;
        _logger = logger;
    }

    public async Task RequestPasswordResetAsync(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _forgotValidator.ValidateAndThrowAsync(request, cancellationToken);

        var token = await _identityService.CreatePasswordResetTokenAsync(request.Email.Trim(), cancellationToken);
        if (token is null)
        {
            // Never log the email: it may be someone probing for accounts, or a typo of a real address.
            _logger.LogInformation("Password reset requested for an email with no account; nothing was sent");
            return;
        }

        // Queued, so the response takes the same time whether or not an email is sent. An email that cannot be
        // sent (email turned off or queue full) is only logged: telling the caller would reveal that the account
        // exists.
        if (!_accountEmails.SendPasswordReset(token))
        {
            _logger.LogWarning(
                "Password reset requested for user {UserId}, but the reset link could not be sent",
                token.UserId);
            return;
        }

        _logger.LogInformation("Password reset requested for user {UserId}; a reset link was queued", token.UserId);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _resetValidator.ValidateAndThrowAsync(request, cancellationToken);

        if (!await _identityService.ResetPasswordAsync(
                request.UserId,
                request.Token,
                request.NewPassword,
                cancellationToken))
        {
            _logger.LogWarning("Password reset for user {UserId} failed: invalid or expired link", request.UserId);
            throw InvalidLink();
        }

        _logger.LogInformation("User {UserId} reset their password; all sessions were ended", request.UserId);
    }

    public async Task ConfirmEmailChangeAsync(
        ConfirmEmailChangeRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _confirmValidator.ValidateAndThrowAsync(request, cancellationToken);

        if (!await _identityService.ConfirmEmailChangeAsync(
                request.UserId,
                request.NewEmail.Trim(),
                request.Token,
                cancellationToken))
        {
            _logger.LogWarning("Email change for user {UserId} failed: invalid or expired link", request.UserId);
            throw InvalidLink();
        }

        _logger.LogInformation("User {UserId} confirmed a new email; all sessions were ended", request.UserId);
    }

    private static ValidationException InvalidLink() =>
        new([new ValidationFailure(nameof(ResetPasswordRequest.Token), ErrorMessages.InvalidOrExpiredLink)]);
}
