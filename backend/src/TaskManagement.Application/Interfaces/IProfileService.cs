using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Application.DTOs.Profile;

namespace TaskManagement.Application.Interfaces;

/// <summary>
/// The signed-in user's own profile. Every operation acts on <c>userId</c> from the access token only.
/// </summary>
public interface IProfileService
{
    Task<ProfileDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken);

    Task<ProfileDto> UpdateProfileAsync(
        Guid userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken);

    /// <summary>
    /// Replaces the profile picture with an uploaded image after checking its real type, size and dimensions.
    /// </summary>
    Task<ProfileDto> UploadAvatarAsync(
        Guid userId,
        Stream content,
        string contentType,
        CancellationToken cancellationToken);

    Task<ProfileDto> RemoveAvatarAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Changes the password and returns a new access token, since every older one stops working.</summary>
    Task<LoginResponse> ChangePasswordAsync(
        Guid userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken);

    /// <summary>
    /// Opens a stored profile picture, or returns <c>null</c> when the name is not one this service generates
    /// or no such file exists.
    /// </summary>
    Task<AvatarFile?> GetAvatarAsync(string fileName, CancellationToken cancellationToken);

    /// <summary>Emails a confirmation link to the new address; nothing changes until it is opened.</summary>
    Task RequestEmailChangeAsync(Guid userId, ChangeEmailRequest request, CancellationToken cancellationToken);
}
