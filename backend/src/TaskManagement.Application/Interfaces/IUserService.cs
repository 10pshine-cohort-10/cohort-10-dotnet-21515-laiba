using TaskManagement.Application.DTOs.Common;
using TaskManagement.Application.DTOs.Users;

namespace TaskManagement.Application.Interfaces;

/// <summary>
/// Read-only user queries.
/// </summary>
public interface IUserService
{
    Task<UserDto> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken);

    Task<PagedResult<UserSummaryDto>> GetUsersAsync(PaginationQuery query, CancellationToken cancellationToken);
}
