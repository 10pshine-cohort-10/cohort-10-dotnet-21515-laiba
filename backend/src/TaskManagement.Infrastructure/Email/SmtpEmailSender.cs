using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using Microsoft.Extensions.Options;
using TaskManagement.Application.DTOs.Email;
using TaskManagement.Application.Interfaces;

namespace TaskManagement.Infrastructure.Email;

/// <summary>
/// Sends email through the configured SMTP server, with TLS unless sending to a local mail catcher.
/// </summary>
public sealed class SmtpEmailSender : IEmailSender
{
    private const int TimeoutMilliseconds = 30_000;

    private readonly IOptionsMonitor<SmtpOptions> _options;

    public SmtpEmailSender(IOptionsMonitor<SmtpOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        _options = options;
    }

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);

        var options = _options.CurrentValue;
        if (!options.IsConfigured)
        {
            throw new InvalidOperationException("SMTP is not configured: set Smtp:Host and the related settings.");
        }

        using var mail = new MailMessage
        {
            From = new MailAddress(options.SenderEmail, options.SenderName),
            Subject = message.Subject,
            Body = message.TextBody,
            IsBodyHtml = false,
        };
        mail.To.Add(new MailAddress(message.To));
        mail.AlternateViews.Add(
            AlternateView.CreateAlternateViewFromString(message.HtmlBody, null, MediaTypeNames.Text.Html));

        using var client = new SmtpClient(options.Host, options.Port)
        {
            EnableSsl = options.EnableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            Timeout = TimeoutMilliseconds,
        };

        if (!string.IsNullOrEmpty(options.Username))
        {
            client.Credentials = new NetworkCredential(options.Username, options.Password);
        }

        await client.SendMailAsync(mail, cancellationToken);
    }
}
