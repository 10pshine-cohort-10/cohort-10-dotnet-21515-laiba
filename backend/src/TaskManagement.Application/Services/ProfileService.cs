using System.Text.RegularExpressions;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.Extensions.Logging;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Application.DTOs.Profile;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Images;
using TaskManagement.Application.Interfaces;

namespace TaskManagement.Application.Services;

public sealed partial class ProfileService : IProfileService
{
    /// <summary>The field name upload errors are reported under, matching the form field.</summary>
    public const string AvatarField = "File";

    private const int ReadChunkBytes = 81_920;

    private readonly IIdentityService _identityService;
    private readonly IFileStorage _fileStorage;
    private readonly ITokenService _tokenService;
    private readonly IAccountEmailSender _accountEmails;
    private readonly IValidator<UpdateProfileRequest> _profileValidator;
    private readonly IValidator<ChangePasswordRequest> _passwordValidator;
    private readonly IValidator<ChangeEmailRequest> _emailValidator;
    private readonly ILogger<ProfileService> _logger;

    public ProfileService(
        IIdentityService identityService,
        IFileStorage fileStorage,
        ITokenService tokenService,
        IAccountEmailSender accountEmails,
        IValidator<UpdateProfileRequest> profileValidator,
        IValidator<ChangePasswordRequest> passwordValidator,
        IValidator<ChangeEmailRequest> emailValidator,
        ILogger<ProfileService> logger)
    {
        ArgumentNullException.ThrowIfNull(identityService);
        ArgumentNullException.ThrowIfNull(fileStorage);
        ArgumentNullException.ThrowIfNull(tokenService);
        ArgumentNullException.ThrowIfNull(accountEmails);
        ArgumentNullException.ThrowIfNull(profileValidator);
        ArgumentNullException.ThrowIfNull(passwordValidator);
        ArgumentNullException.ThrowIfNull(emailValidator);
        ArgumentNullException.ThrowIfNull(logger);

        _identityService = identityService;
        _fileStorage = fileStorage;
        _tokenService = tokenService;
        _accountEmails = accountEmails;
        _profileValidator = profileValidator;
        _passwordValidator = passwordValidator;
        _emailValidator = emailValidator;
        _logger = logger;
    }

    public async Task<ProfileDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _identityService.GetProfileAsync(userId, cancellationToken)
            ?? throw new NotFoundException(ErrorMessages.UserNotFound);
    }

    public async Task<ProfileDto> UpdateProfileAsync(
        Guid userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _profileValidator.ValidateAndThrowAsync(request, cancellationToken);

        var profile = await _identityService.UpdateProfileAsync(
            userId,
            request.Name.Trim(),
            BlankToNull(request.Bio),
            BlankToNull(request.PhoneNumber),
            cancellationToken);

        _logger.LogInformation("User {UserId} updated their profile", userId);
        return profile;
    }

    public async Task<ProfileDto> UploadAvatarAsync(
        Guid userId,
        Stream content,
        string contentType,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(contentType);

        using var buffer = await ReadLimitedAsync(content, cancellationToken);
        var image = ImageInspector.Inspect(buffer.GetBuffer().AsSpan(0, (int)buffer.Length))
            ?? throw AvatarError(ErrorMessages.AvatarUnsupported);

        // The declared type must agree with the bytes, so a file is never served as something it is not.
        if (!string.Equals(contentType, image.Format.MimeType(), StringComparison.OrdinalIgnoreCase))
        {
            throw AvatarError(ErrorMessages.AvatarTypeMismatch);
        }

        if (image.Width is < AvatarRules.MinDimension or > AvatarRules.MaxDimension
            || image.Height is < AvatarRules.MinDimension or > AvatarRules.MaxDimension)
        {
            throw AvatarError(ErrorMessages.AvatarDimensions);
        }

        // The name is generated here, never taken from the upload, so it cannot point anywhere else.
        var fileName = $"{Guid.NewGuid():N}.{image.Format.Extension()}";
        buffer.Position = 0;
        await _fileStorage.SaveAsync(fileName, buffer, cancellationToken);

        string? previous;
        try
        {
            previous = await _identityService.SetAvatarAsync(userId, fileName, cancellationToken);
        }
        catch
        {
            await _fileStorage.DeleteAsync(fileName, CancellationToken.None);
            throw;
        }

        await DeleteQuietlyAsync(previous);
        _logger.LogInformation("User {UserId} changed their profile picture", userId);
        return await GetProfileAsync(userId, cancellationToken);
    }

    public async Task<ProfileDto> RemoveAvatarAsync(Guid userId, CancellationToken cancellationToken)
    {
        var previous = await _identityService.SetAvatarAsync(userId, null, cancellationToken);
        await DeleteQuietlyAsync(previous);

        _logger.LogInformation("User {UserId} removed their profile picture", userId);
        return await GetProfileAsync(userId, cancellationToken);
    }

    public async Task<LoginResponse> ChangePasswordAsync(
        Guid userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _passwordValidator.ValidateAndThrowAsync(request, cancellationToken);

        var user = await _identityService.ChangePasswordAsync(
            userId,
            request.CurrentPassword,
            request.NewPassword,
            cancellationToken);

        _logger.LogInformation("User {UserId} changed their password; other sessions were ended", userId);
        return _tokenService.CreateAccessToken(user);
    }

    public async Task RequestEmailChangeAsync(
        Guid userId,
        ChangeEmailRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _emailValidator.ValidateAndThrowAsync(request, cancellationToken);

        var newEmail = request.NewEmail.Trim();
        var profile = await GetProfileAsync(userId, cancellationToken);
        if (string.Equals(profile.Email, newEmail, StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException([new ValidationFailure(nameof(request.NewEmail), ErrorMessages.SameEmail)]);
        }

        if (!await _identityService.CheckPasswordAsync(userId, request.CurrentPassword, cancellationToken))
        {
            _logger.LogWarning("User {UserId} gave a wrong password when changing their email", userId);
            throw new ValidationException(
                [new ValidationFailure(nameof(request.CurrentPassword), ErrorMessages.IncorrectPassword)]);
        }

        if (await _identityService.EmailExistsAsync(newEmail, cancellationToken))
        {
            throw new ConflictException(ErrorMessages.DuplicateEmail);
        }

        var token = await _identityService.CreateEmailChangeTokenAsync(userId, newEmail, cancellationToken);

        // The user is signed in and asked for this email, so say so when it cannot be sent (email turned off or
        // queue full) instead of answering as if a link were on its way. Nothing changed yet, so the request can simply be repeated.
        if (!_accountEmails.SendEmailChangeConfirmation(token))
        {
            _logger.LogWarning("User {UserId} asked to change their email, but the link could not be sent", userId);
            throw new ServiceUnavailableException(ErrorMessages.EmailNotQueued);
        }

        _logger.LogInformation("User {UserId} asked to change their email; a confirmation link was queued", userId);
    }

    public async Task<AvatarFile?> GetAvatarAsync(string fileName, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(fileName);

        var match = AvatarFileName().Match(fileName);
        if (!match.Success)
        {
            return null;
        }

        var stream = await _fileStorage.OpenReadAsync(fileName, cancellationToken);
        return stream is null ? null : new AvatarFile(stream, ContentTypeFor(match.Groups["extension"].Value));
    }

    private static string ContentTypeFor(string extension) =>
        Enum.GetValues<ImageFormat>().First(format => format.Extension() == extension).MimeType();

    // Exactly the names UploadAvatarAsync generates: a GUID in hex and one of the extensions it writes.
    [GeneratedRegex("^[0-9a-f]{32}\\.(?<extension>png|jpg|webp)$", RegexOptions.CultureInvariant)]
    private static partial Regex AvatarFileName();

    private static async Task<MemoryStream> ReadLimitedAsync(Stream content, CancellationToken cancellationToken)
    {
        var buffer = new MemoryStream();
        var chunk = new byte[ReadChunkBytes];
        int read;
        while ((read = await content.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > AvatarRules.MaxBytes)
            {
                await buffer.DisposeAsync();
                throw AvatarError(ErrorMessages.AvatarTooLarge);
            }

            buffer.Write(chunk, 0, read);
        }

        return buffer;
    }

    private async Task DeleteQuietlyAsync(string? fileName)
    {
        if (fileName is null)
        {
            return;
        }

        try
        {
            await _fileStorage.DeleteAsync(fileName, CancellationToken.None);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The profile already points elsewhere; an orphaned file is harmless and can be cleaned up later.
            _logger.LogWarning(ex, "Could not delete the replaced profile picture {FileName}", fileName);
        }
    }

    private static ValidationException AvatarError(string message) =>
        new([new ValidationFailure(AvatarField, message)]);

    private static string? BlankToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
