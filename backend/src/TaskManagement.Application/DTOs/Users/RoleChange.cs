namespace TaskManagement.Application.DTOs.Users;

/// <summary>
/// The result of a role change: the user as they are now, and the role they had before.
/// </summary>
public sealed record RoleChange(UserSummaryDto User, string PreviousRole);
