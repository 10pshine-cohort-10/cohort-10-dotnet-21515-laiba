using TaskManagement.Application.DTOs.Common;
using TaskManagement.Application.DTOs.Profile;
using TaskManagement.Application.DTOs.Users;
using TaskManagement.Application.DTOs.Auth;

namespace TaskManagement.Application.Interfaces;

/// <summary>
/// Persistence-facing abstraction over user accounts, implemented with ASP.NET Core Identity in Infrastructure.
/// </summary>
public interface IIdentityService
{
    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken);

    /// <summary>
    /// Creates a user with a hashed password and assigns the given role.
    /// Throws <c>ValidationException</c> if the password policy rejects the password,
    /// or <c>ConflictException</c> if the email is already registered.
    /// </summary>
    Task<UserDto> CreateUserAsync(
        string name,
        string email,
        string password,
        string role,
        CancellationToken cancellationToken);

    /// <summary>
    /// Returns the user and their session stamp when the email and password match, otherwise <c>null</c>.
    /// </summary>
    Task<AuthenticatedUser?> ValidateCredentialsAsync(
        string email,
        string password,
        CancellationToken cancellationToken);

    /// <summary>
    /// True while the user exists and <paramref name="sessionStamp"/> is still their current session stamp,
    /// i.e. their role, password and email have not changed since the token was issued.
    /// </summary>
    Task<bool> IsSessionValidAsync(Guid userId, string sessionStamp, CancellationToken cancellationToken);

    Task<UserDto?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Returns the names of the user's roles, or <c>null</c> if the user does not exist.
    /// </summary>
    Task<IReadOnlyList<string>?> GetUserRolesAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Returns a page of users ordered by name. A <paramref name="role"/> of <c>Admin</c> or <c>User</c> limits
    /// the page to that role and <paramref name="search"/> to names or emails containing it; <c>null</c> for
    /// either means no filter.
    /// </summary>
    Task<PagedResult<UserSummaryDto>> GetUsersAsync(
        int page,
        int pageSize,
        string? role,
        string? search,
        CancellationToken cancellationToken);

    /// <summary>
    /// Gives the user exactly <paramref name="role"/> and ends their current sessions. Throws
    /// <c>NotFoundException</c> for an unknown user, and <c>ConflictException</c> when the change would leave no
    /// Admin or collides with a concurrent change. Changing to the current role changes nothing.
    /// </summary>
    Task<RoleChange> ChangeRoleAsync(Guid userId, string role, CancellationToken cancellationToken);

    Task<ProfileDto?> GetProfileAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Saves the editable profile fields. Throws <c>NotFoundException</c> for an unknown user.</summary>
    Task<ProfileDto> UpdateProfileAsync(
        Guid userId,
        string name,
        string? bio,
        string? phoneNumber,
        CancellationToken cancellationToken);

    /// <summary>
    /// Points the user's avatar at <paramref name="fileName"/> (null removes it) and returns the previous file
    /// name, so the caller can delete that file. Throws <c>NotFoundException</c> for an unknown user.
    /// </summary>
    Task<string?> SetAvatarAsync(Guid userId, string? fileName, CancellationToken cancellationToken);

    /// <summary>
    /// Changes the password after checking the current one, ending every other session. Throws
    /// <c>ValidationException</c> for a wrong current password or a new one the policy rejects.
    /// </summary>
    Task<AuthenticatedUser> ChangePasswordAsync(
        Guid userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken);

    Task<bool> CheckPasswordAsync(Guid userId, string password, CancellationToken cancellationToken);

    /// <summary>A password reset token for the account with this email, or <c>null</c> if there is none.</summary>
    Task<AccountToken?> CreatePasswordResetTokenAsync(string email, CancellationToken cancellationToken);

    /// <summary>
    /// Sets a new password with a reset token, ending every session. Returns <c>false</c> when the user or
    /// token is unknown, used or expired; throws <c>ValidationException</c> when the policy rejects the password.
    /// </summary>
    Task<bool> ResetPasswordAsync(
        Guid userId,
        string token,
        string newPassword,
        CancellationToken cancellationToken);

    /// <summary>
    /// A token confirming that the user wants <paramref name="newEmail"/> as their sign-in email, addressed to
    /// that new email. Throws <c>NotFoundException</c> for an unknown user.
    /// </summary>
    Task<AccountToken> CreateEmailChangeTokenAsync(
        Guid userId,
        string newEmail,
        CancellationToken cancellationToken);

    /// <summary>
    /// Changes the sign-in email with a confirmation token, ending every session. Returns <c>false</c> when the
    /// user or token is unknown, used or expired; throws <c>ConflictException</c> if the email is now taken.
    /// </summary>
    Task<bool> ConfirmEmailChangeAsync(
        Guid userId,
        string newEmail,
        string token,
        CancellationToken cancellationToken);
}
