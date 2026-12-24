using TaskManagement.Application.DTOs.Common;
using TaskManagement.Application.DTOs.Users;

namespace TaskManagement.Application.Interfaces;

/// <summary>
/// User queries and the Admin-only role management.
/// </summary>
public interface IUserService
{
    Task<UserDto> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken);

    Task<PagedResult<UserSummaryDto>> GetUsersAsync(UserQuery query, CancellationToken cancellationToken);

    /// <summary>
    /// Admin only: gives <paramref name="userId"/> the requested role. Logged for audit.
    /// </summary>
    Task<UserSummaryDto> ChangeRoleAsync(
        Guid actorUserId,
        Guid userId,
        ChangeRoleRequest request,
        CancellationToken cancellationToken);
}
