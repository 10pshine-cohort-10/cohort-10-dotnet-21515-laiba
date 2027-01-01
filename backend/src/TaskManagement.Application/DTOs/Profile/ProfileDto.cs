namespace TaskManagement.Application.DTOs.Profile;

/// <summary>
/// The signed-in user's own profile. <see cref="AvatarUrl"/> is relative to the API's base URL;
/// <see cref="CreatedAtUtc"/> is null for accounts created before it was recorded.
/// </summary>
public sealed record ProfileDto(
    Guid Id,
    string Name,
    string Email,
    string Role,
    string? Bio,
    string? PhoneNumber,
    string? AvatarUrl,
    DateTime? CreatedAtUtc);
