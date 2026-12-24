namespace TaskManagement.Application.DTOs.Users;

/// <summary>
/// Body of <c>PUT /api/users/{id}/role</c>: the role the user should have, <c>Admin</c> or <c>User</c>.
/// </summary>
public sealed record ChangeRoleRequest(string Role);
