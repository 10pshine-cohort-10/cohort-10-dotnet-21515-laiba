using TaskManagement.Application.DTOs.Common;

namespace TaskManagement.Application.DTOs.Users;

/// <summary>
/// Paging plus optional role and text filters for the user list.
/// </summary>
public sealed record UserQuery : PaginationQuery
{
    /// <summary>
    /// Only users with this role (<c>Admin</c> or <c>User</c>). Null lists every user.
    /// </summary>
    public string? Role { get; init; }

    /// <summary>
    /// Text the name or email must contain, ignoring case. Blank means no text filter.
    /// </summary>
    public string? Search { get; init; }
}
