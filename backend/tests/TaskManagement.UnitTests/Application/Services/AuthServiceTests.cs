using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Application.DTOs.Users;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Interfaces;
using TaskManagement.Application.Services;
using TaskManagement.Application.Validators;
using TaskManagement.Domain.Constants;

namespace TaskManagement.UnitTests.Application.Services;

public class AuthServiceTests
{
    private const string ValidPassword = "Str0ng!Pass";

    private readonly Mock<IIdentityService> _identityService = new();
    private readonly Mock<ITokenService> _tokenService = new();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _sut = new AuthService(
            _identityService.Object,
            _tokenService.Object,
            new RegisterRequestValidator(),
            new LoginRequestValidator(),
            NullLogger<AuthService>.Instance);
    }

    [Fact]
    public async Task RegisterAsync_ValidRequest_CreatesAccountWithUserRole()
    {
        var created = new UserDto(Guid.NewGuid(), "Jane", "jane@example.com", Roles.User);
        _identityService
            .Setup(s => s.CreateUserAsync("Jane", "jane@example.com", ValidPassword, Roles.User, It.IsAny<CancellationToken>()))
            .ReturnsAsync(created);

        var result = await _sut.RegisterAsync(
            new RegisterRequest(" Jane ", " jane@example.com ", ValidPassword),
            CancellationToken.None);

        result.Should().Be(created);
        _identityService.Verify(
            s => s.CreateUserAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), Roles.Admin, It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_EmailAlreadyRegistered_ThrowsConflictException()
    {
        _identityService
            .Setup(s => s.EmailExistsAsync("taken@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var act = () => _sut.RegisterAsync(
            new RegisterRequest("Jane", "taken@example.com", ValidPassword),
            CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>().WithMessage(ErrorMessages.DuplicateEmail);
        _identityService.Verify(
            s => s.CreateUserAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_InvalidEmail_ThrowsValidationExceptionWithoutTouchingStore()
    {
        var act = () => _sut.RegisterAsync(
            new RegisterRequest("Jane", "not-an-email", ValidPassword),
            CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
        _identityService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsAccessToken()
    {
        var user = new AuthenticatedUser(new UserDto(Guid.NewGuid(), "Jane", "jane@example.com", Roles.User), "stamp");
        var token = new LoginResponse("token", "Bearer", DateTime.UtcNow.AddHours(1));
        _identityService
            .Setup(s => s.ValidateCredentialsAsync("jane@example.com", ValidPassword, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _tokenService.Setup(t => t.CreateAccessToken(user)).Returns(token);

        var result = await _sut.LoginAsync(new LoginRequest("jane@example.com", ValidPassword), CancellationToken.None);

        result.Should().Be(token);
    }

    [Fact]
    public async Task LoginAsync_InvalidCredentials_ThrowsInvalidCredentialsExceptionWithGenericMessage()
    {
        _identityService
            .Setup(s => s.ValidateCredentialsAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AuthenticatedUser?)null);

        var act = () => _sut.LoginAsync(new LoginRequest("jane@example.com", "Wrong!Pass1"), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidCredentialsException>().WithMessage(ErrorMessages.InvalidCredentials);
        _tokenService.Verify(t => t.CreateAccessToken(It.IsAny<AuthenticatedUser>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_EmptyPassword_ThrowsValidationException()
    {
        var act = () => _sut.LoginAsync(new LoginRequest("jane@example.com", string.Empty), CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
    }
}
