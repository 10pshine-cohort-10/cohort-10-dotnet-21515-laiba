namespace TaskManagement.Application.DTOs.Users;

/// <summary>
/// Minimal user information used for listing users (e.g. for task assignment).
/// </summary>
public sealed record UserSummaryDto(Guid Id, string Name, string Email);
