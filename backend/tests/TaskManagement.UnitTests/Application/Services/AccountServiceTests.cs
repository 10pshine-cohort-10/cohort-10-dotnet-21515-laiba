using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Application.Interfaces;
using TaskManagement.Application.Services;
using TaskManagement.Application.Validators;

namespace TaskManagement.UnitTests.Application.Services;

public class AccountServiceTests
{
    private const string NewPassword = "N3w!Password";

    private readonly Mock<IIdentityService> _identityService = new();
    private readonly Mock<IAccountEmailSender> _accountEmails = new();
    private readonly AccountService _sut;

    public AccountServiceTests()
    {
        _sut = new AccountService(
            _identityService.Object,
            _accountEmails.Object,
            new ForgotPasswordRequestValidator(),
            new ResetPasswordRequestValidator(),
            new ConfirmEmailChangeRequestValidator(),
            NullLogger<AccountService>.Instance);
    }

    [Fact]
    public async Task RequestPasswordResetAsync_UnknownEmail_CompletesWithoutSendingAnything()
    {
        _identityService
            .Setup(s => s.CreatePasswordResetTokenAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AccountToken?)null);

        var act = () => _sut.RequestPasswordResetAsync(new ForgotPasswordRequest("nobody@example.com"), CancellationToken.None);

        await act.Should().NotThrowAsync();
        _accountEmails.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RequestPasswordResetAsync_KnownEmail_SendsResetLink()
    {
        var token = new AccountToken(Guid.NewGuid(), "Jane", "jane@example.com", "token");
        _identityService
            .Setup(s => s.CreatePasswordResetTokenAsync("jane@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);
        _accountEmails.Setup(e => e.SendPasswordReset(token)).Returns(true);

        await _sut.RequestPasswordResetAsync(new ForgotPasswordRequest(" jane@example.com "), CancellationToken.None);

        _accountEmails.Verify(e => e.SendPasswordReset(token), Times.Once);
    }

    [Fact]
    public async Task RequestPasswordResetAsync_QueueRefusesTheEmail_CompletesLikeAnyOtherRequest()
    {
        var token = new AccountToken(Guid.NewGuid(), "Jane", "jane@example.com", "token");
        _identityService
            .Setup(s => s.CreatePasswordResetTokenAsync("jane@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);
        _accountEmails.Setup(e => e.SendPasswordReset(token)).Returns(false);

        var act = () => _sut.RequestPasswordResetAsync(new ForgotPasswordRequest("jane@example.com"), CancellationToken.None);

        await act.Should().NotThrowAsync();
        _accountEmails.Verify(e => e.SendPasswordReset(token), Times.Once);
    }

    [Fact]
    public async Task ResetPasswordAsync_InvalidOrExpiredToken_ThrowsValidationExceptionWithGenericLinkError()
    {
        _identityService
            .Setup(s => s.ResetPasswordAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var act = () => _sut.ResetPasswordAsync(
            new ResetPasswordRequest(Guid.NewGuid(), "expired", NewPassword),
            CancellationToken.None);

        (await act.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainSingle(e =>
                e.PropertyName == nameof(ResetPasswordRequest.Token)
                && e.ErrorMessage == ErrorMessages.InvalidOrExpiredLink);
    }

    [Fact]
    public async Task ResetPasswordAsync_ValidToken_Completes()
    {
        var userId = Guid.NewGuid();
        _identityService
            .Setup(s => s.ResetPasswordAsync(userId, "token", NewPassword, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var act = () => _sut.ResetPasswordAsync(new ResetPasswordRequest(userId, "token", NewPassword), CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task ConfirmEmailChangeAsync_InvalidToken_ThrowsValidationException()
    {
        _identityService
            .Setup(s => s.ConfirmEmailChangeAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var act = () => _sut.ConfirmEmailChangeAsync(
            new ConfirmEmailChangeRequest(Guid.NewGuid(), "new@example.com", "bad"),
            CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
    }
}
