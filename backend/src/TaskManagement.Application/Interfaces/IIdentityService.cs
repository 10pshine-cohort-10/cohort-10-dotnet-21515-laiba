using TaskManagement.Application.DTOs.Common;
using TaskManagement.Application.DTOs.Users;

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
    /// Returns the user when the email and password match, otherwise <c>null</c>.
    /// </summary>
    Task<UserDto?> ValidateCredentialsAsync(string email, string password, CancellationToken cancellationToken);

    Task<UserDto?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Returns the names of the user's roles, or <c>null</c> if the user does not exist.
    /// </summary>
    Task<IReadOnlyList<string>?> GetUserRolesAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Returns a page of users ordered by name. A <paramref name="role"/> of <c>Admin</c> or <c>User</c> limits
    /// the page to that role; <c>null</c> lists everyone.
    /// </summary>
    Task<PagedResult<UserSummaryDto>> GetUsersAsync(
        int page,
        int pageSize,
        string? role,
        CancellationToken cancellationToken);
}
