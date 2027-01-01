using TaskManagement.Application.DTOs.Common;

namespace TaskManagement.Application.DTOs.Users;

/// <summary>
/// Paging plus an optional role filter for the user list.
/// </summary>
public sealed record UserQuery : PaginationQuery
{
    /// <summary>
    /// Only users with this role (<c>Admin</c> or <c>User</c>). Null lists every user.
    /// </summary>
    public string? Role { get; init; }
}
