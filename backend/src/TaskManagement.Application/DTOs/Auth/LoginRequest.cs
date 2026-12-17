namespace TaskManagement.Application.DTOs.Auth;

/// <summary>
/// Login request with the user's credentials.
/// </summary>
public sealed record LoginRequest(string Email, string Password);
