namespace TaskManagement.Application.DTOs.Auth;

/// <summary>
/// Access token issued after a successful login.
/// </summary>
public sealed record LoginResponse(string AccessToken, string TokenType, DateTime ExpiresAtUtc);
