namespace TaskManagement.Application.DTOs.Users;

/// <summary>
/// Minimal user information used for listing users (e.g. for task assignment and role management).
/// <see cref="AvatarUrl"/> is relative to the API's base URL.
/// </summary>
public sealed record UserSummaryDto(Guid Id, string Name, string Email, string Role, string? AvatarUrl = null);
