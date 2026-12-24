using System.Globalization;
using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Application.DTOs.Email;
using TaskManagement.Application.Interfaces;

namespace TaskManagement.Infrastructure.Email;

/// <summary>
/// Writes the account emails and queues them. Links point at the configured front-end, and carry the user
/// id and token in the URL fragment, which browsers never send to a server or put in a Referer header.
/// While email is off (Smtp:Host is empty) nothing is written or queued, so no link is ever built from an
/// empty AccountEmails:FrontendBaseUrl.
/// </summary>
public sealed class AccountEmailSender : IAccountEmailSender
{
    public const string ResetPasswordPath = "/reset-password";
    public const string ConfirmEmailPath = "/confirm-email";

    private const string ProductName = "Task Management";

    private readonly IEmailQueue _queue;
    private readonly AccountEmailOptions _options;
    private readonly IOptionsMonitor<SmtpOptions> _smtp;
    private readonly ILogger<AccountEmailSender> _logger;

    public AccountEmailSender(
        IEmailQueue queue,
        IOptions<AccountEmailOptions> options,
        IOptionsMonitor<SmtpOptions> smtp,
        ILogger<AccountEmailSender> logger)
    {
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(smtp);
        ArgumentNullException.ThrowIfNull(logger);

        _queue = queue;
        _options = options.Value;
        _smtp = smtp;
        _logger = logger;
    }

    public bool SendPasswordReset(AccountToken token)
    {
        ArgumentNullException.ThrowIfNull(token);

        if (!IsEmailEnabled())
        {
            return false;
        }

        var link = BuildLink(ResetPasswordPath, ("userId", token.UserId.ToString()), ("token", token.Token));

        return Enqueue(new EmailMessage(
            token.Email,
            $"Reset your {ProductName} password",
            RenderHtml(
                token.Name,
                "Reset your password",
                "We received a request to reset the password for your account. Choose a new password with the "
                + "button below.",
                "Reset password",
                link,
                "If you did not ask for this, you can ignore this email: your password stays the same."),
            RenderText(
                token.Name,
                "We received a request to reset the password for your account. Open this link to choose a new "
                + "password:",
                link,
                "If you did not ask for this, you can ignore this email: your password stays the same.")));
    }

    public bool SendEmailChangeConfirmation(AccountToken token)
    {
        ArgumentNullException.ThrowIfNull(token);

        if (!IsEmailEnabled())
        {
            return false;
        }

        var link = BuildLink(
            ConfirmEmailPath,
            ("userId", token.UserId.ToString()),
            ("email", token.Email),
            ("token", token.Token));

        return Enqueue(new EmailMessage(
            token.Email,
            $"Confirm your new {ProductName} email",
            RenderHtml(
                token.Name,
                "Confirm your new email",
                "You asked to use this address to sign in to your account. Your sign-in email changes only once "
                + "you confirm with the button below.",
                "Confirm email",
                link,
                "If you did not ask for this, ignore this email and your sign-in email stays the same."),
            RenderText(
                token.Name,
                "You asked to use this address to sign in to your account. Open this link to confirm:",
                link,
                "If you did not ask for this, ignore this email and your sign-in email stays the same.")));
    }

    private bool IsEmailEnabled()
    {
        if (_smtp.CurrentValue.IsConfigured)
        {
            return true;
        }

        _logger.LogWarning("Email is turned off (Smtp:Host is empty), so an account email was not sent");
        return false;
    }

    private bool Enqueue(EmailMessage message)
    {
        if (_queue.TryEnqueue(message))
        {
            return true;
        }

        _logger.LogError("The email queue is full; an email was dropped: {Subject}", message.Subject);
        return false;
    }

    private string BuildLink(string path, params (string Name, string Value)[] values)
    {
        var fragment = string.Join(
            '&',
            values.Select(v => $"{v.Name}={Uri.EscapeDataString(v.Value)}"));

        return $"{_options.FrontendBaseUrl.TrimEnd('/')}{path}#{fragment}";
    }

    private string ExpiryNote() => string.Create(
        CultureInfo.InvariantCulture,
        $"This link works once and expires in {_options.TokenLifetimeMinutes} minutes.");

    private string RenderText(string name, string intro, string link, string ignoreNote) =>
        $"""
        Hi {name},

        {intro}

        {link}

        {ExpiryNote()}

        {ignoreNote}

        - The {ProductName} team
        """;

    // Inline styles and tables, because many email clients ignore style sheets.
    private string RenderHtml(
        string name,
        string heading,
        string intro,
        string buttonLabel,
        string link,
        string ignoreNote)
    {
        var href = WebUtility.HtmlEncode(link);

        return $"""
            <!DOCTYPE html>
            <html lang="en">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"></head>
            <body style="margin:0;padding:0;background-color:#f4f5f7;font-family:Segoe UI,Helvetica,Arial,sans-serif;color:#1f2937;">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background-color:#f4f5f7;padding:32px 16px;">
                <tr><td align="center">
                  <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:520px;background-color:#ffffff;border-radius:12px;border:1px solid #e5e7eb;">
                    <tr><td style="padding:24px 32px;border-bottom:1px solid #e5e7eb;font-size:16px;font-weight:600;color:#4f46e5;">{ProductName}</td></tr>
                    <tr><td style="padding:32px;">
                      <h1 style="margin:0 0 16px;font-size:20px;line-height:28px;color:#111827;">{WebUtility.HtmlEncode(heading)}</h1>
                      <p style="margin:0 0 16px;font-size:15px;line-height:24px;">Hi {WebUtility.HtmlEncode(name)},</p>
                      <p style="margin:0 0 24px;font-size:15px;line-height:24px;">{WebUtility.HtmlEncode(intro)}</p>
                      <table role="presentation" cellpadding="0" cellspacing="0"><tr><td style="border-radius:8px;background-color:#4f46e5;">
                        <a href="{href}" style="display:inline-block;padding:12px 24px;font-size:15px;font-weight:600;color:#ffffff;text-decoration:none;">{WebUtility.HtmlEncode(buttonLabel)}</a>
                      </td></tr></table>
                      <p style="margin:24px 0 8px;font-size:13px;line-height:20px;color:#6b7280;">{WebUtility.HtmlEncode(ExpiryNote())}</p>
                      <p style="margin:0 0 8px;font-size:13px;line-height:20px;color:#6b7280;">If the button does not work, copy this link into your browser:</p>
                      <p style="margin:0 0 24px;font-size:13px;line-height:20px;word-break:break-all;"><a href="{href}" style="color:#4f46e5;">{href}</a></p>
                      <p style="margin:0;font-size:13px;line-height:20px;color:#6b7280;">{WebUtility.HtmlEncode(ignoreNote)}</p>
                    </td></tr>
                  </table>
                  <p style="margin:16px 0 0;font-size:12px;color:#9ca3af;">This is an automated message from {ProductName}. Please do not reply.</p>
                </td></tr>
              </table>
            </body>
            </html>
            """;
    }
}
