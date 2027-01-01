using TaskManagement.Application.DTOs.Email;

namespace TaskManagement.Application.Interfaces;

/// <summary>
/// Hands emails to a background sender, so a request never waits for (or reveals) delivery.
/// </summary>
public interface IEmailQueue
{
    /// <summary>Returns <c>false</c> when the queue is full and the email was dropped.</summary>
    bool TryEnqueue(EmailMessage message);
}
