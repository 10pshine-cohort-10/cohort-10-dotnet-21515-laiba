namespace TaskManagement.Application.DTOs.Users;

/// <summary>
/// A user's public profile, including their role.
/// </summary>
public sealed record UserDto(Guid Id, string Name, string Email, string Role);
