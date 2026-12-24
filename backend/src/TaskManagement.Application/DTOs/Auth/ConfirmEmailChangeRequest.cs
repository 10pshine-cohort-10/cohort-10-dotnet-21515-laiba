namespace TaskManagement.Application.DTOs.Auth;

/// <summary>
/// Body of <c>POST /api/auth/confirm-email-change</c>, with the values from the emailed link.
/// </summary>
public sealed record ConfirmEmailChangeRequest(Guid UserId, string NewEmail, string Token);
