using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Application.DTOs.Email;
using TaskManagement.Application.Interfaces;
using TaskManagement.Infrastructure.Email;

namespace TaskManagement.UnitTests.Infrastructure.Email;

public class AccountEmailSenderTests
{
    private const string FrontendBaseUrl = "https://tasks.example.com/";

    private readonly Mock<IEmailQueue> _queue = new();
    private readonly Mock<IOptionsMonitor<SmtpOptions>> _smtp = new();
    private readonly AccountEmailSender _sut;
    private EmailMessage? _queued;

    public AccountEmailSenderTests()
    {
        _queue.Setup(q => q.TryEnqueue(It.IsAny<EmailMessage>()))
            .Callback<EmailMessage>(m => _queued = m)
            .Returns(true);
        _smtp.Setup(o => o.CurrentValue).Returns(new SmtpOptions { Host = "smtp.example.com" });
        _sut = new AccountEmailSender(
            _queue.Object,
            Options.Create(new AccountEmailOptions { FrontendBaseUrl = FrontendBaseUrl, TokenLifetimeMinutes = 30 }),
            _smtp.Object,
            NullLogger<AccountEmailSender>.Instance);
    }

    [Fact]
    public void SendPasswordReset_Token_LinksToConfiguredFrontendWithEncodedTokenInFragment()
    {
        var userId = Guid.NewGuid();

        _sut.SendPasswordReset(new AccountToken(userId, "Jane", "jane@example.com", "a+b/c="));

        _queued!.To.Should().Be("jane@example.com");
        var expectedLink = $"https://tasks.example.com/reset-password#userId={userId}&token=a%2Bb%2Fc%3D";
        _queued.TextBody.Should().Contain(expectedLink).And.Contain("30 minutes");
        _queued.HtmlBody.Should().Contain($"href=\"{expectedLink.Replace("&", "&amp;", StringComparison.Ordinal)}\"");
    }

    [Fact]
    public void SendPasswordReset_NameWithMarkup_IsHtmlEncoded()
    {
        _sut.SendPasswordReset(new AccountToken(Guid.NewGuid(), "<script>x</script>", "jane@example.com", "t"));

        _queued!.HtmlBody.Should().NotContain("<script>").And.Contain("&lt;script&gt;");
    }

    [Fact]
    public void SendEmailChangeConfirmation_Token_SendsToNewAddressWithEmailInLink()
    {
        var userId = Guid.NewGuid();

        _sut.SendEmailChangeConfirmation(new AccountToken(userId, "Jane", "new+tag@example.com", "tok"));

        _queued!.To.Should().Be("new+tag@example.com");
        _queued.TextBody.Should().Contain(
            $"https://tasks.example.com/confirm-email#userId={userId}&email=new%2Btag%40example.com&token=tok");
    }

    [Fact]
    public void SendPasswordReset_Queued_ReturnsTrue()
    {
        _sut.SendPasswordReset(new AccountToken(Guid.NewGuid(), "Jane", "jane@example.com", "t"))
            .Should().BeTrue();
    }

    [Fact]
    public void SendPasswordReset_QueueFull_ReturnsFalseWithoutThrowing()
    {
        _queue.Setup(q => q.TryEnqueue(It.IsAny<EmailMessage>())).Returns(false);

        _sut.SendPasswordReset(new AccountToken(Guid.NewGuid(), "Jane", "jane@example.com", "t"))
            .Should().BeFalse();
    }

    [Fact]
    public void SendEmailChangeConfirmation_QueueFull_ReturnsFalse()
    {
        _queue.Setup(q => q.TryEnqueue(It.IsAny<EmailMessage>())).Returns(false);

        _sut.SendEmailChangeConfirmation(new AccountToken(Guid.NewGuid(), "Jane", "new@example.com", "t"))
            .Should().BeFalse();
    }

    [Fact]
    public void SendPasswordReset_EmailTurnedOffAndNoFrontendUrl_ReturnsFalseAndQueuesNothing()
    {
        var sut = CreateSenderWithEmailTurnedOff();

        sut.SendPasswordReset(new AccountToken(Guid.NewGuid(), "Jane", "jane@example.com", "t"))
            .Should().BeFalse();

        _queue.Verify(q => q.TryEnqueue(It.IsAny<EmailMessage>()), Times.Never);
    }

    [Fact]
    public void SendEmailChangeConfirmation_EmailTurnedOffAndNoFrontendUrl_ReturnsFalseAndQueuesNothing()
    {
        var sut = CreateSenderWithEmailTurnedOff();

        sut.SendEmailChangeConfirmation(new AccountToken(Guid.NewGuid(), "Jane", "new@example.com", "t"))
            .Should().BeFalse();

        _queue.Verify(q => q.TryEnqueue(It.IsAny<EmailMessage>()), Times.Never);
    }

    private AccountEmailSender CreateSenderWithEmailTurnedOff()
    {
        var smtp = new Mock<IOptionsMonitor<SmtpOptions>>();
        smtp.Setup(o => o.CurrentValue).Returns(new SmtpOptions { Host = string.Empty });
        return new AccountEmailSender(
            _queue.Object,
            Options.Create(new AccountEmailOptions { FrontendBaseUrl = string.Empty }),
            smtp.Object,
            NullLogger<AccountEmailSender>.Instance);
    }
}
