namespace TaskManagement.Application.DTOs.Profile;

/// <summary>
/// Starts an email change: a confirmation link goes to <see cref="NewEmail"/>, and the sign-in email only
/// changes once it is opened. The current password proves the request comes from the account holder.
/// </summary>
public sealed record ChangeEmailRequest(string NewEmail, string CurrentPassword);
