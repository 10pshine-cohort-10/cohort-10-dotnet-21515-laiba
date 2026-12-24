namespace TaskManagement.Application.DTOs.Auth;

/// <summary>
/// Body of <c>POST /api/auth/reset-password</c>, with the user id and token from the emailed link.
/// </summary>
public sealed record ResetPasswordRequest(Guid UserId, string Token, string NewPassword);
