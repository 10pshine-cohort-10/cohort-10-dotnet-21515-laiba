using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Application.DTOs.Profile;
using TaskManagement.Application.DTOs.Users;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Interfaces;
using TaskManagement.Application.Services;
using TaskManagement.Application.Validators;
using TaskManagement.Domain.Constants;
using TaskManagement.UnitTests.Common;

namespace TaskManagement.UnitTests.Application.Services;

public class ProfileServiceTests
{
    private const string Password = "Str0ng!Pass";

    private static readonly Guid UserId = Guid.NewGuid();

    private readonly Mock<IIdentityService> _identityService = new();
    private readonly Mock<IFileStorage> _fileStorage = new();
    private readonly Mock<ITokenService> _tokenService = new();
    private readonly Mock<IAccountEmailSender> _accountEmails = new();
    private readonly ProfileService _sut;

    public ProfileServiceTests()
    {
        _sut = new ProfileService(
            _identityService.Object,
            _fileStorage.Object,
            _tokenService.Object,
            _accountEmails.Object,
            new UpdateProfileRequestValidator(),
            new ChangePasswordRequestValidator(),
            new ChangeEmailRequestValidator(),
            NullLogger<ProfileService>.Instance);

        _identityService
            .Setup(s => s.GetProfileAsync(UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Profile("jane@example.com"));
    }

    [Fact]
    public async Task GetProfileAsync_UnknownUser_ThrowsNotFoundException()
    {
        var act = () => _sut.GetProfileAsync(Guid.NewGuid(), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task UpdateProfileAsync_ValidRequest_SavesTrimmedValuesAndBlankAsNull()
    {
        var request = new UpdateProfileRequest("  Jane Doe  ", "   ", " +44 20 7946 0958 ");

        await _sut.UpdateProfileAsync(UserId, request, CancellationToken.None);

        _identityService.Verify(
            s => s.UpdateProfileAsync(UserId, "Jane Doe", null, "+44 20 7946 0958", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateProfileAsync_InvalidRequest_ThrowsValidationExceptionWithoutSaving()
    {
        var act = () => _sut.UpdateProfileAsync(UserId, new UpdateProfileRequest(string.Empty, null, null), CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
        _identityService.Verify(
            s => s.UpdateProfileAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UploadAvatarAsync_ValidPng_StoresUnderGeneratedNameAndDeletesPrevious()
    {
        string? storedName = null;
        _fileStorage
            .Setup(s => s.SaveAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .Callback<string, Stream, CancellationToken>((name, _, _) => storedName = name)
            .Returns(Task.CompletedTask);
        _identityService
            .Setup(s => s.SetAvatarAsync(UserId, It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("0123456789abcdef0123456789abcdef.jpg");

        await _sut.UploadAvatarAsync(UserId, new MemoryStream(TestImages.Png(256, 256)), "image/png", CancellationToken.None);

        storedName.Should().MatchRegex("^[0-9a-f]{32}\\.png$");
        _identityService.Verify(s => s.SetAvatarAsync(UserId, storedName, It.IsAny<CancellationToken>()), Times.Once);
        _fileStorage.Verify(
            s => s.DeleteAsync("0123456789abcdef0123456789abcdef.jpg", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    public static TheoryData<byte[], string, string> RejectedUploads => new()
    {
        { "GIF89a, not an image we accept"u8.ToArray(), "image/gif", ErrorMessages.AvatarUnsupported },
        { "<svg xmlns='http://www.w3.org/2000/svg'/>"u8.ToArray(), "image/png", ErrorMessages.AvatarUnsupported },
        { TestImages.Png(256, 256), "image/jpeg", ErrorMessages.AvatarTypeMismatch },
        { TestImages.Jpeg(32, 256), "image/jpeg", ErrorMessages.AvatarDimensions },
        { TestImages.WebPExtended(5000, 256), "image/webp", ErrorMessages.AvatarDimensions },
    };

    [Theory]
    [MemberData(nameof(RejectedUploads))]
    public async Task UploadAvatarAsync_RejectedFile_ThrowsValidationExceptionAndStoresNothing(
        byte[] content,
        string contentType,
        string expectedError)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(contentType);
        ArgumentNullException.ThrowIfNull(expectedError);

        var act = () => _sut.UploadAvatarAsync(UserId, new MemoryStream(content), contentType, CancellationToken.None);

        (await act.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainSingle(e =>
                e.PropertyName == ProfileService.AvatarField && e.ErrorMessage == expectedError);
        _fileStorage.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UploadAvatarAsync_LargerThanLimit_ThrowsValidationExceptionAndStoresNothing()
    {
        var content = new byte[AvatarRules.MaxBytes + 1];
        TestImages.Png(256, 256).CopyTo(content, 0);

        var act = () => _sut.UploadAvatarAsync(UserId, new MemoryStream(content), "image/png", CancellationToken.None);

        (await act.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainSingle(e => e.ErrorMessage == ErrorMessages.AvatarTooLarge);
        _fileStorage.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UploadAvatarAsync_SavingProfileFails_DeletesTheNewFile()
    {
        _identityService
            .Setup(s => s.SetAvatarAsync(UserId, It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException(ErrorMessages.UserNotFound));

        var act = () => _sut.UploadAvatarAsync(UserId, new MemoryStream(TestImages.Png(256, 256)), "image/png", CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        _fileStorage.Verify(
            s => s.DeleteAsync(It.IsRegex("^[0-9a-f]{32}\\.png$"), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RemoveAvatarAsync_HasAvatar_ClearsItAndDeletesTheFile()
    {
        _identityService
            .Setup(s => s.SetAvatarAsync(UserId, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync("0123456789abcdef0123456789abcdef.png");

        await _sut.RemoveAvatarAsync(UserId, CancellationToken.None);

        _fileStorage.Verify(
            s => s.DeleteAsync("0123456789abcdef0123456789abcdef.png", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RemoveAvatarAsync_FileCannotBeDeleted_StillReturnsTheUpdatedProfile()
    {
        _identityService
            .Setup(s => s.SetAvatarAsync(UserId, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync("0123456789abcdef0123456789abcdef.png");
        _fileStorage
            .Setup(s => s.DeleteAsync("0123456789abcdef0123456789abcdef.png", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException("Access to the path is denied."));

        var profile = await _sut.RemoveAvatarAsync(UserId, CancellationToken.None);

        profile.Should().Be(Profile("jane@example.com"));
    }

    [Theory]
    [InlineData("../appsettings.json")]
    [InlineData("0123456789abcdef0123456789abcdef.svg")]
    [InlineData("0123456789ABCDEF0123456789ABCDEF.png")]
    [InlineData("avatar.png")]
    public async Task GetAvatarAsync_NameNotGeneratedByUpload_ReturnsNullWithoutOpeningStorage(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);

        var avatar = await _sut.GetAvatarAsync(fileName, CancellationToken.None);

        avatar.Should().BeNull();
        _fileStorage.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetAvatarAsync_StoredWebP_ReturnsStreamWithWebPContentType()
    {
        const string fileName = "0123456789abcdef0123456789abcdef.webp";
        _fileStorage
            .Setup(s => s.OpenReadAsync(fileName, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemoryStream());

        var avatar = await _sut.GetAvatarAsync(fileName, CancellationToken.None);

        avatar!.ContentType.Should().Be("image/webp");
    }

    [Fact]
    public async Task ChangePasswordAsync_Succeeds_ReturnsTokenForTheNewSession()
    {
        var user = new AuthenticatedUser(new UserDto(UserId, "Jane", "jane@example.com", Roles.User), "new-stamp");
        var token = new LoginResponse("token", "Bearer", DateTime.UtcNow.AddHours(1));
        _identityService
            .Setup(s => s.ChangePasswordAsync(UserId, Password, "N3w!Password", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _tokenService.Setup(t => t.CreateAccessToken(user)).Returns(token);

        var result = await _sut.ChangePasswordAsync(UserId, new ChangePasswordRequest(Password, "N3w!Password"), CancellationToken.None);

        result.Should().Be(token);
    }

    [Fact]
    public async Task RequestEmailChangeAsync_WrongPassword_ThrowsValidationExceptionAndSendsNothing()
    {
        _identityService
            .Setup(s => s.CheckPasswordAsync(UserId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var act = () => _sut.RequestEmailChangeAsync(UserId, new ChangeEmailRequest("new@example.com", "Wr0ng!Pass"), CancellationToken.None);

        (await act.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainSingle(e => e.ErrorMessage == ErrorMessages.IncorrectPassword);
        _accountEmails.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RequestEmailChangeAsync_SameEmailInOtherCase_ThrowsValidationException()
    {
        var act = () => _sut.RequestEmailChangeAsync(UserId, new ChangeEmailRequest("JANE@example.com", Password), CancellationToken.None);

        (await act.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainSingle(e => e.ErrorMessage == ErrorMessages.SameEmail);
    }

    [Fact]
    public async Task RequestEmailChangeAsync_EmailTaken_ThrowsConflictException()
    {
        _identityService
            .Setup(s => s.CheckPasswordAsync(UserId, Password, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _identityService
            .Setup(s => s.EmailExistsAsync("taken@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var act = () => _sut.RequestEmailChangeAsync(UserId, new ChangeEmailRequest("taken@example.com", Password), CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
        _accountEmails.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RequestEmailChangeAsync_Valid_SendsConfirmationToNewAddressWithoutChangingEmail()
    {
        var token = new AccountToken(UserId, "Jane", "new@example.com", "token");
        _identityService
            .Setup(s => s.CheckPasswordAsync(UserId, Password, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _identityService
            .Setup(s => s.CreateEmailChangeTokenAsync(UserId, "new@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);
        _accountEmails.Setup(e => e.SendEmailChangeConfirmation(token)).Returns(true);

        await _sut.RequestEmailChangeAsync(UserId, new ChangeEmailRequest(" new@example.com ", Password), CancellationToken.None);

        _accountEmails.Verify(e => e.SendEmailChangeConfirmation(token), Times.Once);
        _identityService.Verify(
            s => s.ConfirmEmailChangeAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RequestEmailChangeAsync_QueueRefusesTheEmail_ThrowsServiceUnavailableException()
    {
        var token = new AccountToken(UserId, "Jane", "new@example.com", "token");
        _identityService
            .Setup(s => s.CheckPasswordAsync(UserId, Password, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _identityService
            .Setup(s => s.CreateEmailChangeTokenAsync(UserId, "new@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);
        _accountEmails.Setup(e => e.SendEmailChangeConfirmation(token)).Returns(false);

        var act = () => _sut.RequestEmailChangeAsync(UserId, new ChangeEmailRequest("new@example.com", Password), CancellationToken.None);

        (await act.Should().ThrowAsync<ServiceUnavailableException>())
            .WithMessage(ErrorMessages.EmailNotQueued);
    }

    private static ProfileDto Profile(string email) =>
        new(UserId, "Jane", email, Roles.User, null, null, null, null);
}
