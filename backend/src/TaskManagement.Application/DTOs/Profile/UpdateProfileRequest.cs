namespace TaskManagement.Application.DTOs.Profile;

/// <summary>
/// The profile fields a user may edit themselves. Email, role and password have their own operations.
/// </summary>
public sealed record UpdateProfileRequest(string Name, string? Bio, string? PhoneNumber);
