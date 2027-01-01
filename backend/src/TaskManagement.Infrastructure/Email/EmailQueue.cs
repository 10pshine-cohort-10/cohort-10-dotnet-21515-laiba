using System.Threading.Channels;
using TaskManagement.Application.DTOs.Email;
using TaskManagement.Application.Interfaces;

namespace TaskManagement.Infrastructure.Email;

/// <summary>
/// A bounded in-memory queue between requests and <see cref="EmailDispatcher"/>. Queued emails are lost if
/// the process stops; the user can ask again for a new link.
/// </summary>
public sealed class EmailQueue : IEmailQueue
{
    public const int Capacity = 100;

    private readonly Channel<EmailMessage> _channel = Channel.CreateBounded<EmailMessage>(
        new BoundedChannelOptions(Capacity)
        {
            // With Wait, TryWrite returns false when the queue is full (DropWrite would report success).
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
        });

    public ChannelReader<EmailMessage> Reader => _channel.Reader;

    public bool TryEnqueue(EmailMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        return _channel.Writer.TryWrite(message);
    }
}
