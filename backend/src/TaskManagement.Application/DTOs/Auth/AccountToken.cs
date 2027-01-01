namespace TaskManagement.Application.DTOs.Auth;

/// <summary>
/// A single-use, time-limited Identity token for an account email (password reset or email change), with
/// what the email needs. <see cref="Email"/> is the address to send it to. Never log <see cref="Token"/>.
/// </summary>
public sealed record AccountToken(Guid UserId, string Name, string Email, string Token);
