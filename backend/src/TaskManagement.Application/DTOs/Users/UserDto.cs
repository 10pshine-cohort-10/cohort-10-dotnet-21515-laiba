namespace TaskManagement.Application.DTOs.Users;

/// <summary>
/// A user's public profile, including their role. <see cref="AvatarUrl"/> is relative to the API's base URL.
/// </summary>
public sealed record UserDto(Guid Id, string Name, string Email, string Role, string? AvatarUrl = null);
