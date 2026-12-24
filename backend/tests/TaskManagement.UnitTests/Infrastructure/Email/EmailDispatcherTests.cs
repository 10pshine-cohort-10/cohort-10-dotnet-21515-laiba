using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using TaskManagement.Application.DTOs.Email;
using TaskManagement.Application.Interfaces;
using TaskManagement.Infrastructure.Email;

namespace TaskManagement.UnitTests.Infrastructure.Email;

public class EmailDispatcherTests
{
    [Fact]
    public async Task ExecuteAsync_SendFails_LogsErrorWithoutBodyAndKeepsSendingLaterEmails()
    {
        var queue = new EmailQueue();
        var sender = new Mock<IEmailSender>();
        var logger = new Mock<ILogger<EmailDispatcher>>();
        var secondSent = new TaskCompletionSource();
        sender.Setup(s => s.SendAsync(It.Is<EmailMessage>(m => m.To == "first@example.com"), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new System.Net.Mail.SmtpException("Mailbox unavailable"));
        sender.Setup(s => s.SendAsync(It.Is<EmailMessage>(m => m.To == "second@example.com"), It.IsAny<CancellationToken>()))
            .Callback(() => secondSent.SetResult())
            .Returns(Task.CompletedTask);
        using var dispatcher = new EmailDispatcher(queue, sender.Object, logger.Object);

        await dispatcher.StartAsync(CancellationToken.None);
        queue.TryEnqueue(new EmailMessage("first@example.com", "Reset", "<p>secret-token</p>", "secret-token"));
        queue.TryEnqueue(new EmailMessage("second@example.com", "Reset", "<p>t</p>", "t"));
        await secondSent.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await dispatcher.StopAsync(CancellationToken.None);

        logger.Verify(
            l => l.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) =>
                    !$"{state}".Contains("secret-token") && !$"{state}".Contains("first@example.com")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public void TryEnqueue_QueueFull_ReturnsFalse()
    {
        var queue = new EmailQueue();
        for (var i = 0; i < EmailQueue.Capacity; i++)
        {
            queue.TryEnqueue(new EmailMessage("a@example.com", "s", "h", "t"));
        }

        queue.TryEnqueue(new EmailMessage("a@example.com", "s", "h", "t")).Should().BeFalse();
    }
}
