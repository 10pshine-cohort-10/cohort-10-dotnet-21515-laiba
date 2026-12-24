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
    private readonly ConcurrentQueue<EmailMessage> _failed = new();

    public bool Fail { get; set; }

    public IReadOnlyCollection<EmailMessage> Sent => _sent;

    /// <summary>Emails whose delivery was attempted while <see cref="Fail"/> was set.</summary>
    public IReadOnlyCollection<EmailMessage> Failed => _failed;

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);

        if (Fail)
        {
            _failed.Enqueue(message);
            throw new System.Net.Mail.SmtpException("The SMTP server is unreachable.");
        }

        _sent.Enqueue(message);
        return Task.CompletedTask;
    }

    /// <summary>Waits for the background dispatcher to send an email to <paramref name="to"/>.</summary>
    public Task<EmailMessage> WaitForEmailToAsync(string to)
    {
        ArgumentNullException.ThrowIfNull(to);

        return WaitForAsync(_sent, to, "sent");
    }

    /// <summary>
    /// Waits for the background dispatcher to try, and fail, to send an email to <paramref name="to"/>.
    /// </summary>
    public Task<EmailMessage> WaitForFailedEmailToAsync(string to)
    {
        ArgumentNullException.ThrowIfNull(to);

        return WaitForAsync(_failed, to, "attempted");
    }

    private static async Task<EmailMessage> WaitForAsync(
        ConcurrentQueue<EmailMessage> messages,
        string to,
        string outcome)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            var message = messages.LastOrDefault(m => string.Equals(m.To, to, StringComparison.OrdinalIgnoreCase));
            if (message is not null)
            {
                return message;
            }

            await Task.Delay(50);
        }

        throw new TimeoutException($"No email to {to} was {outcome}.");
    }
}
