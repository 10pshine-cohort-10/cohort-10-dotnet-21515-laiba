using System.Net.Mail;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TaskManagement.Application.Interfaces;

namespace TaskManagement.Infrastructure.Email;

/// <summary>
/// Sends queued emails one at a time in the background. A failed email is logged and dropped, so an SMTP
/// outage never fails or slows down a request, and responses never reveal whether an email went out.
/// </summary>
public sealed class EmailDispatcher : BackgroundService
{
    private readonly EmailQueue _queue;
    private readonly IEmailSender _sender;
    private readonly ILogger<EmailDispatcher> _logger;

    public EmailDispatcher(EmailQueue queue, IEmailSender sender, ILogger<EmailDispatcher> logger)
    {
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(sender);
        ArgumentNullException.ThrowIfNull(logger);

        _queue = queue;
        _sender = sender;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in _queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await _sender.SendAsync(message, stoppingToken);
                _logger.LogInformation("Email sent: {Subject}", message.Subject);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            // Any failure (SMTP error, bad address, missing configuration) must not stop the dispatcher: an
            // exception escaping a background service would stop the whole API.
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Neither the recipient nor the body is logged: the body holds a single-use link. The exception
                // itself is not logged either, because SMTP errors can quote the recipient's address or the
                // server's reply; only its type and the SMTP status code are.
                _logger.LogError(
                    "Sending an email failed: {Subject} ({ErrorType}, SMTP status {SmtpStatus})",
                    message.Subject,
                    ex.GetType().Name,
                    (ex as SmtpException)?.StatusCode);
            }
        }
    }
}
