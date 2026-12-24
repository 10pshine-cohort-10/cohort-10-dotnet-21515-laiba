using System.Collections.Concurrent;
using TaskManagement.Application.DTOs.Email;
using TaskManagement.Application.Interfaces;

namespace TaskManagement.UnitTests.Common;

/// <summary>
/// Records emails instead of sending them, and can be told to fail like an unreachable SMTP server.
/// </summary>
public sealed class RecordingEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> _sent = new();

    public bool Fail { get; set; }

    public IReadOnlyCollection<EmailMessage> Sent => _sent;

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);

        if (Fail)
        {
            throw new System.Net.Mail.SmtpException("The SMTP server is unreachable.");
        }

        _sent.Enqueue(message);
        return Task.CompletedTask;
    }

    /// <summary>Waits for the background dispatcher to send an email to <paramref name="to"/>.</summary>
    public async Task<EmailMessage> WaitForEmailToAsync(string to)
    {
        ArgumentNullException.ThrowIfNull(to);

        for (var attempt = 0; attempt < 100; attempt++)
        {
            var message = _sent.LastOrDefault(m => string.Equals(m.To, to, StringComparison.OrdinalIgnoreCase));
            if (message is not null)
            {
                return message;
            }

            await Task.Delay(50);
        }

        throw new TimeoutException($"No email to {to} was sent.");
    }
}
