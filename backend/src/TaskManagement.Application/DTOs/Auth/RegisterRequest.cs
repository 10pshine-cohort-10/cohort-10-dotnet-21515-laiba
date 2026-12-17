namespace TaskManagement.Application.DTOs.Auth;

/// <summary>
/// Public registration request. Deliberately has no role property: every registered account is a normal user.
/// </summary>
public sealed record RegisterRequest(string Name, string Email, string Password);
